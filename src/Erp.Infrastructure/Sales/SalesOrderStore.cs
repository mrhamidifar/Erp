using Erp.Application.Sales;
using Erp.Contracts.Sales;
using Erp.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

using Erp.Infrastructure.Common.Auditing;
namespace Erp.Infrastructure.Sales;

public sealed class SalesOrderStore(SalesDbContext db, IConfiguration configuration, TimeProvider? clock = null) : ISalesOrderStore
{
    public async Task<SalesOrderPage> ListAsync(SalesOrderListRequest request, CancellationToken cancellationToken)
    {
        if (request.Page < 1 || request.PageSize is < 1 or > 100 || request.Page > 1000000
            || request.DateFrom > request.DateTo || request.OrderNumber?.Length > 50)
            throw new SalesValidationException("Invalid sales paging/filter parameters.");
        var query = db.Orders.AsNoTracking();
        if (request.CustomerId is { } customer) query = query.Where(x => x.CustomerId == customer);
        if (request.HeaderProductGroupId is { } group) query = query.Where(x => x.HeaderProductGroupId == group);
        if (!string.IsNullOrWhiteSpace(request.OrderNumber)) query = query.Where(x => x.OrderNumber.Contains(request.OrderNumber.Trim()));
        if (request.DateFrom is { } from) query = query.Where(x => x.OrderDate >= from);
        if (request.DateTo is { } to) query = query.Where(x => x.OrderDate <= to);
        var typedFilters = SalesOrderFilterContract.Parse(request.Filters);
        query = ApplyFilters(query, typedFilters);
        var count = await query.CountAsync(cancellationToken);
        var sorted = (request.SortBy, request.Descending) switch
        {
            ("id", false) => query.OrderBy(x => x.Id),
            ("id", true) => query.OrderByDescending(x => x.Id),
            ("orderNumber", false) => query.OrderBy(x => x.OrderNumber),
            ("orderNumber", true) => query.OrderByDescending(x => x.OrderNumber),
            ("orderDate", false) => query.OrderBy(x => x.OrderDate),
            ("orderDate", true) => query.OrderByDescending(x => x.OrderDate),
            ("customerName", false) => query.OrderBy(x => x.CustomerName),
            ("customerName", true) => query.OrderByDescending(x => x.CustomerName),
            _ => throw new SalesValidationException("Unsupported sales sort field.")
        };
        var items = await sorted.ThenBy(x => x.Id).Skip((request.Page - 1) * request.PageSize).Take(request.PageSize)
            .Select(x => new SalesOrderListRow(x.Id, x.OrderNumber, x.CustomerId, x.CustomerName, x.HeaderProductGroupId,
                x.OrderDate, x.OrderStatusId, x.Items.Sum(i => i.Quantity))).ToListAsync(cancellationToken);
        return new(items, count, request.Page, request.PageSize);
    }

    /// <summary>ERP-074: مقادیر متمایز ستون از همان جدول سفارش‌های مجاز (soft-deleted حذف شده)؛ فیلتر خود ستون کنار گذاشته می‌شود و سایر فیلترها اعمال می‌شوند.</summary>
    public async Task<SalesOrderFacetPage> FacetsAsync(SalesOrderFacetRequest request, CancellationToken cancellationToken)
    {
        if (request.Page < 1 || request.PageSize is < 1 or > 50 || request.Page > 100000)
            throw new SalesValidationException("پارامترهای صفحه‌بندی facet نامعتبر است.");
        var field = SalesOrderFilterContract.MapFacetField(request.Field);
        var filters = SalesOrderFilterContract.WithoutField(SalesOrderFilterContract.Parse(request.Filters), field);
        var query = ApplyFilters(db.Orders.AsNoTracking(), filters);
        var search = SalesOrderFilterContract.NormalizeDigits(request.Search ?? "").Trim();
        var hasSearch = search.Length > 0;
        var skip = (request.Page - 1) * request.PageSize;
        int total;
        List<SalesOrderFacetItem> items;
        if (field == SalesOrderFilterField.CustomerId)
        {
            var grouped = query.GroupBy(x => new { x.CustomerId, x.CustomerName }).Select(g => new { g.Key.CustomerId, g.Key.CustomerName, Count = g.Count() });
            if (hasSearch)
            {
                var like = search;
                grouped = grouped.Where(x => x.CustomerName.Contains(like) || x.CustomerId.ToString().Contains(like));
            }
            total = await grouped.CountAsync(cancellationToken);
            var rows = await grouped.OrderByDescending(x => x.Count).ThenBy(x => x.CustomerName).ThenBy(x => x.CustomerId)
                .Skip(skip).Take(request.PageSize).ToListAsync(cancellationToken);
            items = rows.Select(x => new SalesOrderFacetItem(x.CustomerId, x.CustomerName, x.Count)).ToList();
        }
        else if (field == SalesOrderFilterField.GroupId)
        {
            var grouped = query.Where(x => x.HeaderProductGroupId != null).GroupBy(x => x.HeaderProductGroupId!.Value)
                .Select(g => new { Id = g.Key, Count = g.Count() });
            if (hasSearch)
            {
                if (!long.TryParse(search, out var searchId)) return new([], 0, request.Page, request.PageSize);
                grouped = grouped.Where(x => x.Id == searchId);
            }
            total = await grouped.CountAsync(cancellationToken);
            var rows = await grouped.OrderByDescending(x => x.Count).ThenBy(x => x.Id).Skip(skip).Take(request.PageSize).ToListAsync(cancellationToken);
            items = rows.Select(x => new SalesOrderFacetItem(x.Id, "", x.Count)).ToList();
        }
        else
        {
            var grouped = query.GroupBy(x => x.OrderStatusId).Select(g => new { Id = (long)g.Key, Count = g.Count() });
            var titles = await db.Statuses.AsNoTracking().ToDictionaryAsync(x => (long)x.Id, x => x.Title, cancellationToken);
            var all = await grouped.ToListAsync(cancellationToken);
            var joined = all.Select(x => new SalesOrderFacetItem(x.Id, titles.TryGetValue(x.Id, out var t) ? t : x.Id.ToString(CultureInfo.InvariantCulture), x.Count));
            if (hasSearch) joined = joined.Where(x => x.Label.Contains(search) || x.Id.ToString(CultureInfo.InvariantCulture).Contains(search));
            var ordered = joined.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();
            total = ordered.Count;
            items = ordered.Skip(skip).Take(request.PageSize).ToList();
        }
        return new(items, total, request.Page, request.PageSize);
    }

    private static IQueryable<SalesOrder> ApplyFilters(IQueryable<SalesOrder> query, IReadOnlyList<SalesOrderFilter> filters)
    {
        foreach (var f in filters)
        {
            switch (f.Field)
            {
                case SalesOrderFilterField.OrderNumber:
                    query = f.Operator == SalesOrderFilterOperator.Equals
                        ? query.Where(x => x.OrderNumber == f.Value)
                        : query.Where(x => x.OrderNumber.Contains(f.Value));
                    break;
                case SalesOrderFilterField.CustomerId:
                    var customerId = long.Parse(f.Value, CultureInfo.InvariantCulture);
                    query = query.Where(x => x.CustomerId == customerId);
                    break;
                case SalesOrderFilterField.GroupId:
                    var groupId = long.Parse(f.Value, CultureInfo.InvariantCulture);
                    query = query.Where(x => x.HeaderProductGroupId == groupId);
                    break;
                case SalesOrderFilterField.StatusId:
                    var statusId = int.Parse(f.Value, CultureInfo.InvariantCulture);
                    query = query.Where(x => x.OrderStatusId == statusId);
                    break;
                case SalesOrderFilterField.OrderDate:
                    var date = DateOnly.ParseExact(f.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    query = f.Operator switch
                    {
                        SalesOrderFilterOperator.Equals => query.Where(x => x.OrderDate == date),
                        SalesOrderFilterOperator.LessOrEqual => query.Where(x => x.OrderDate <= date),
                        SalesOrderFilterOperator.GreaterOrEqual => query.Where(x => x.OrderDate >= date),
                        SalesOrderFilterOperator.Between => BetweenDates(query, date, DateOnly.ParseExact(f.Value2!, "yyyy-MM-dd", CultureInfo.InvariantCulture)),
                        _ => throw new SalesValidationException("فیلتر نامعتبر است.")
                    };
                    break;
                case SalesOrderFilterField.TotalQuantity:
                    var amount = decimal.Parse(f.Value, CultureInfo.InvariantCulture);
                    query = f.Operator switch
                    {
                        SalesOrderFilterOperator.Equals => query.Where(x => x.Items.Sum(i => i.Quantity) == amount),
                        SalesOrderFilterOperator.LessThan => query.Where(x => x.Items.Sum(i => i.Quantity) < amount),
                        SalesOrderFilterOperator.LessOrEqual => query.Where(x => x.Items.Sum(i => i.Quantity) <= amount),
                        SalesOrderFilterOperator.GreaterThan => query.Where(x => x.Items.Sum(i => i.Quantity) > amount),
                        SalesOrderFilterOperator.GreaterOrEqual => query.Where(x => x.Items.Sum(i => i.Quantity) >= amount),
                        SalesOrderFilterOperator.Between => BetweenQuantity(query, amount, decimal.Parse(f.Value2!, CultureInfo.InvariantCulture)),
                        _ => throw new SalesValidationException("فیلتر نامعتبر است.")
                    };
                    break;
                default:
                    throw new SalesValidationException("فیلتر نامعتبر است.");
            }
        }
        return query;

    }

    private static IQueryable<SalesOrder> BetweenDates(IQueryable<SalesOrder> q, DateOnly low, DateOnly high) => q.Where(x => x.OrderDate >= low && x.OrderDate <= high);
    private static IQueryable<SalesOrder> BetweenQuantity(IQueryable<SalesOrder> q, decimal low, decimal high) =>
        q.Where(x => x.Items.Sum(i => i.Quantity) >= low && x.Items.Sum(i => i.Quantity) <= high);

    public async Task<SalesConfiguration> GetConfigurationAsync(CancellationToken cancellationToken) => new(
        await db.SalesTypes.Select(x => new SalesLookup(x.Id, x.Title)).ToListAsync(cancellationToken),
        await db.Units.Select(x => new SalesLookup(x.Id, x.Title)).ToListAsync(cancellationToken),
        await db.Statuses.Select(x => new SalesLookup(x.Id, x.Title)).ToListAsync(cancellationToken));
    public Task<bool> OrderNumberExistsAsync(string number, CancellationToken cancellationToken) => db.Orders.IgnoreQueryFilters().AnyAsync(x => x.OrderNumber == number, cancellationToken);
    public async Task AddAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        // Bypass actor is approved, but its security.User row must already exist. Never seed security here.
        if (!configuration.GetValue("Security:Enabled", true) && !await db.Set<SalesAuditUser>().AnyAsync(x => x.Id == 1, cancellationToken))
            throw new SalesUnavailableException("Development audit actor security.User Id=1 does not exist. Architect must provision/approve audit actor.");
        if (order.Items.Count is < 1 or > 99 || order.HeaderProductGroupId is null or <= 0)
            throw new SalesValidationException("A header product group and 1–99 items are required.");
        // ERP-067: the approved business timezone is Tehran; an omitted setting must not disable sales.
        var zoneId = configuration["Sales:NumberingTimeZoneId"] ?? "Asia/Tehran";
        if (string.IsNullOrWhiteSpace(zoneId))
            zoneId = "Asia/Tehran";
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        { throw new SalesUnavailableException("Sales:NumberingTimeZoneId is invalid."); }
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime((clock ?? TimeProvider.System).GetUtcNow(), zone).DateTime);
        var year = SalesOrderNumber.Year(date);
        if (!db.Database.IsSqlServer()) throw new SalesUnavailableException("Atomic sales numbering requires SQL Server.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Transaction-owned application lock serializes even the first allocation for a year.
        // No process-local lock, unguarded MAX+1, or separately committed counter allocation.
        var resource = $"sales:order-number:{year}";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                    @LockOwner='Transaction', @LockTimeout=15000;
                IF @result < 0 THROW 51001, 'Sales numbering lock unavailable.', 1;
                """, cancellationToken);
        }
        catch (Microsoft.Data.SqlClient.SqlException e) when (e.Number is 51001 or 1205)
        { throw new SalesUnavailableException("Sales numbering is busy; retry the request."); }
        var counter = await db.YearCounters.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.PersianYear == year, cancellationToken);
        if (counter is null)
        {
            counter = new SalesOrderYearCounter { PersianYear = year };
            db.YearCounters.Add(counter);
        }
        if (counter.LastValue >= 9999) throw new SalesConflictException("Yearly sales order counter exhausted (9999).");
        order.OrderNumber = SalesOrderNumber.Header(date, ++counter.LastValue);
        for (var i = 0; i < order.Items.Count; i++) order.Items[i].ItemNumber = SalesOrderNumber.Item(order.OrderNumber, i + 1);
        db.Orders.Add(order);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { throw new SalesConflictException("شماره سفارش یا شناسه پیش‌فاکتور تکراری است."); }
    }
    public Task<SalesOrder?> GetAsync(int id, CancellationToken cancellationToken) => db.Orders.AsNoTracking().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    public Task<SalesOrder?> GetTrackedAsync(int id, CancellationToken cancellationToken) => db.Orders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task UpdateAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { throw new SalesConflictException("شمارهٔ قلم تکراری است یا مقدار ذخیره‌سازی نامعتبر است."); }
    }

    public async Task DeleteAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        // ERP-052 logical delete: DeletedAt set on the order and cascade on its items. The audit
        // interceptor stamps ModifiedBy/ModifiedAt; DeletedBy remains nullable per the six-field contract.
        var now = DateTimeOffset.UtcNow;
        order.DeletedAt = now;
        foreach (var item in order.Items) item.DeletedAt = now;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SalesTrashRow>> ListTrashAsync(CancellationToken cancellationToken) =>
        await db.Orders.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.DeletedAt != null)
            .OrderByDescending(x => x.DeletedAt)
            .Select(x => new SalesTrashRow(x.Id, x.OrderNumber, x.CustomerName, x.DeletedAt))
            .ToListAsync(cancellationToken);

    public async Task<bool> RestoreAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.IgnoreQueryFilters().Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt != null, cancellationToken);
        if (order is null) return false;
        // ERP-074-14: restore clears the soft-delete stamp on header and items; no schema change.
        order.DeletedAt = null;
        foreach (var item in order.Items) item.DeletedAt = null;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<SalesHistoryRow>> HistoryAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (order is null) return [];
        var rows = new List<SalesHistoryRow>();
        if (order.CreatedAt != default) rows.Add(new("ایجاد", order.CreatedBy, null, order.CreatedAt));
        if (order.ModifiedAt is { } modified) rows.Add(new("اصلاح", order.ModifiedBy, null, modified));
        if (order.DeletedAt is { } deleted) rows.Add(new("حذف", order.DeletedBy, null, deleted));
        return rows.OrderByDescending(x => x.At).ToList();
    }

    public async Task<IReadOnlyDictionary<long, int>> EnsureUnitsAsync(IReadOnlyList<SalesLookup> units, CancellationToken cancellationToken)
    {
        // The unit of measure is a Rahkaran product attribute. sales.Unit stays an integer-identity
        // table (ERP-052), so each Rahkaran unit is mirrored here by a stable local code ("r<unitId>")
        // and the returned map translates Rahkaran unit id -> local UnitId for the item FK.
        var result = new Dictionary<long, int>();
        var missing = new List<SalesLookup>();
        var added = new List<Unit>();
        foreach (var unit in units)
        {
            var code = "r" + unit.Id.ToString(CultureInfo.InvariantCulture);
            var local = await db.Units.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
            if (local is null) missing.Add(unit);
            else result[unit.Id] = local.Id;
        }
        foreach (var unit in missing)
        {
            var row = new Unit { Code = "r" + unit.Id.ToString(CultureInfo.InvariantCulture), Title = unit.Title };
            added.Add(row); db.Units.Add(row);
        }
        if (added.Count > 0) await db.SaveChangesAsync(cancellationToken);
        for (var i = 0; i < missing.Count; i++) result[missing[i].Id] = added[i].Id;
        return result;
    }
}

public static class SalesRegistration
{
    public static IServiceCollection AddSales(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddScoped<SecurityAuditInterceptor>();
        services.AddDbContext<SalesDbContext>(options =>
        {
            var connection = configuration.GetConnectionString("Erp");
            if (string.IsNullOrWhiteSpace(connection)) throw new SalesUnavailableException("ConnectionStrings:Erp is missing.");
            options.UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "sales"));
        });
        services.AddScoped<ISalesOrderStore, SalesOrderStore>();
        services.AddScoped<SalesOrderService>();
        services.AddSingleton<IRahkaranEndpointContract, RahkaranEndpointContract>();
        services.AddHttpClient<IRahkaranGateway, RahkaranHttpGateway>().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        return services;
    }
}
