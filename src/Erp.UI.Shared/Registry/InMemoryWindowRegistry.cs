namespace Erp.UI.Shared.Registry;
public class InMemoryWindowRegistry : IWindowRegistry
{
    private static readonly IReadOnlyList<WindowDescriptor> windows = [
        new("about", "درباره سامانه", MudBlazor.Icons.Material.Filled.Info, typeof(Erp.UI.Shared.Desktop.Content.AboutWindow), "سامانه", new(520,360), new(300,220)),
        new("sample-form", "فرم نمونه", MudBlazor.Icons.Material.Filled.Description, typeof(Erp.UI.Shared.Desktop.Content.SampleFormWindow), "نمونه‌ها", new(580,440), new(320,260)),
        new("composition-sample", "ترکیب کامپوننت‌ها", MudBlazor.Icons.Material.Filled.Widgets, typeof(Erp.UI.Shared.Desktop.Content.CompositionSampleWindow), "نمونه‌ها", new(900,600), new(420,320)),
        new("sales-order", "ثبت سفارش مشتری", MudBlazor.Icons.Material.Filled.ShoppingCart, typeof(Erp.UI.Shared.Sales.SalesOrderWindow), "فروش", new(1280,820), new(500,400), "sales.orders.sales_order"),
        new("sales-order-list", "لیست سفارشات", MudBlazor.Icons.Material.Filled.ListAlt, typeof(Erp.UI.Shared.Sales.SalesOrderListWindow), "فروش", new(1280,820), new(500,400), "sales.orders.sales_order"),
        new("sales-trash", "سطل زباله", MudBlazor.Icons.Material.Filled.DeleteSweep, typeof(Erp.UI.Shared.Sales.SalesTrashWindow), "فروش", new(1000,640), new(500,400), "sales.orders.sales_order"),
        new("security-users", "کاربران", MudBlazor.Icons.Material.Filled.People, typeof(Erp.UI.Shared.Security.UsersWindow), "امنیت", new(1000,680), new(500,360), "security.users.user_list"),
        new("security-roles", "نقش‌ها", MudBlazor.Icons.Material.Filled.Groups, typeof(Erp.UI.Shared.Security.RolesWindow), "امنیت", new(850,620), new(450,340), "security.roles.role_list"),
        new("security-role-permissions", "مجوزهای نقش", MudBlazor.Icons.Material.Filled.AccountTree, typeof(Erp.UI.Shared.Security.RolePermissionsWindow), "امنیت", new(950,700), new(500,360), "security.roles.role_permissions"),
        new("security-nodes", "درخت مجوزها", MudBlazor.Icons.Material.Filled.AccountTree, typeof(Erp.UI.Shared.Security.NodesWindow), "امنیت", new(950,700), new(500,360), "security.permissions.node_tree"),
        new("security-sessions", "نشست‌های من", MudBlazor.Icons.Material.Filled.Devices, typeof(Erp.UI.Shared.Security.SessionsWindow), "امنیت", new(950,650), new(500,360), "security.sessions.my_sessions"),
        new("security-audit", "گزارش ورود", MudBlazor.Icons.Material.Filled.History, typeof(Erp.UI.Shared.Security.AuditWindow), "امنیت", new(1000,700), new(500,360), "security.audit.login_audit"),
        new("security-settings", "تنظیمات امنیت", MudBlazor.Icons.Material.Filled.Settings, typeof(Erp.UI.Shared.Security.SettingsWindow), "امنیت", new(800,650), new(450,340), "security.settings.security_settings")];

    public Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(windows);
    }
}
