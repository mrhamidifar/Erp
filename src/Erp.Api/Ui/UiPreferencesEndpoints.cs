using System.Security.Claims;
using Microsoft.Data.SqlClient;
using Erp.Api.Security;
using Erp.Application.Ui;
using Erp.Contracts.Ui;

namespace Erp.Api.Ui;

public static class UiPreferencesEndpoints
{
    public static void MapUiPreferencesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/ui").WithTags("UiPreferences");
        group.RequireAuthorization();
        // Optional feature storage: when the ui schema/tables are missing (migration not applied), report a clear
        // actionable error instead of a generic 500 so views/pins can fail independently without breaking the grid.
        group.AddEndpointFilter(async (context, next) =>
        {
            try { return await next(context); }
            catch (SqlException ex) when (IsMissingUiStorage(ex))
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("UiPreferencesEndpoints");
                logger.LogWarning(ex, "UI preferences storage (schema ui) is missing in the database.");
                return Results.Json(new { code = "ui_preferences_unavailable", message = SchemaMissingMessage }, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        });

        var views = group.MapGroup("/grid-views");
        views.MapGet("", async (ClaimsPrincipal principal, IUiPreferencesStore store, CancellationToken ct, string? gridKey = null) =>
            principal.UserId() is { } userId
                ? Results.Ok(await store.ListGridViewsAsync(userId, gridKey, ct))
                : Results.Unauthorized());
        views.MapPost("", async (ClaimsPrincipal principal, SaveUiGridViewRequest request, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            try { return Results.Ok(await store.SaveGridViewAsync(userId, request, ct)); }
            catch (UiPreferenceValidationException e) { return Error(e.Message); }
        });
        views.MapDelete("/{id:int}", async (ClaimsPrincipal principal, int id, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            return await store.DeleteGridViewAsync(userId, id, ct) ? Results.NoContent() : Results.NotFound();
        });

        var pins = group.MapGroup("/pins");
        pins.MapGet("", async (ClaimsPrincipal principal, IUiPreferencesStore store, CancellationToken ct) =>
            principal.UserId() is { } userId
                ? Results.Ok(await store.ListPinsAsync(userId, ct))
                : Results.Unauthorized());
        pins.MapPost("", async (ClaimsPrincipal principal, PinUiRecordRequest request, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            try { return Results.Ok(await store.PinAsync(userId, request, ct)); }
            catch (UiPreferenceValidationException e) { return Error(e.Message); }
        });
        pins.MapDelete("/{id:int}", async (ClaimsPrincipal principal, int id, IUiPreferencesStore store, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId) return Results.Unauthorized();
            return await store.UnpinAsync(userId, id, ct) ? Results.NoContent() : Results.NotFound();
        });
    }

    private static IResult Error(string message) =>
        Results.Json(new { code = "ui_preference_validation", message }, statusCode: StatusCodes.Status400BadRequest);

    private const string SchemaMissingMessage =
        "تنظیمات ذخیره‌شدهٔ کاربران در پایگاه داده آماده نیست: schema «ui» یا جدول‌های ui.UserGridView / ui.UserPinnedRecord ساخته نشده‌اند؛ اعمال migration تنظیمات کاربران لازم است.";

    private static bool IsMissingUiStorage(SqlException ex) =>
        ex.Number == 208 && ex.Message.Contains("'ui.", StringComparison.OrdinalIgnoreCase);
}
