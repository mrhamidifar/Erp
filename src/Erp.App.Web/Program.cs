using Erp.App.Web.Components;
using Erp.App.Web.Security;
using Erp.Contracts;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();
builder.Services.AddTransient<MudBlazor.MudLocalizer, Erp.UI.Shared.ErpMudLocalizer>();
// MudBlazor v9 only consults the custom MudLocalizer when the UI culture is not English;
// pin the app UI (and formatting) culture to fa-IR so Persian aria-labels are actually applied.
var faCulture = System.Globalization.CultureInfo.GetCultureInfo("fa-IR");
builder.Services.Configure<Microsoft.AspNetCore.Builder.RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(faCulture, faCulture);
    options.SupportedCultures = [faCulture];
    options.SupportedUICultures = [faCulture];
});
builder.Services.AddScoped<DesktopState>();
builder.Services.AddScoped<InMemoryWindowRegistry>();
builder.Services.AddScoped<IWindowRegistry>(provider => new PermissionWindowRegistry(provider.GetRequiredService<InMemoryWindowRegistry>(), provider.GetRequiredService<ICurrentUser>(), provider.GetRequiredService<IConfiguration>()));

// ---------------------------------------------------------------------------
// BFF: the browser gets a Data-Protection-protected session cookie; tokens stay here.
// Phase 1 store is IMemoryCache, so an App.Web restart signs everyone out (ERP-045).
// ---------------------------------------------------------------------------
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://127.0.0.1:5091";
var apiBaseUri = new Uri(apiBaseUrl.TrimEnd('/') + "/");

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IBffSessionStore, MemoryBffSessionStore>();
builder.Services.AddScoped<BffSessionContext>();
builder.Services.AddSingleton<BffTokenProvider>();
builder.Services.AddTransient<BffTokenHandler>();
builder.Services.AddScoped<BffApiClient>();
builder.Services.AddScoped<Erp.Contracts.Security.ISecurityApi, BffSecurityApi>();
builder.Services.AddScoped<Erp.Contracts.Sales.ISalesApi, Erp.App.Web.Sales.BffSalesApi>();
builder.Services.AddScoped<Erp.Contracts.Ui.IUiPreferencesApi, Erp.App.Web.Ui.BffUiPreferencesApi>();
builder.Services.AddScoped<Erp.UI.Shared.Components.IErpGridViewStore, Erp.UI.Shared.Components.RemoteGridViewStore>();
builder.Services.AddScoped<BffAccountService>();
builder.Services.AddScoped<BffCurrentUser>();
builder.Services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<BffCurrentUser>());
builder.Services.AddScoped<Erp.UI.Shared.Sales.ISalesChangeNotifier, Erp.UI.Shared.Sales.SalesChangeNotifier>();
builder.Services.AddScoped<Erp.UI.Shared.Components.IErpNotifier>(provider =>
    new Erp.UI.Shared.Components.MudErpNotifier(provider.GetService<MudBlazor.ISnackbar>()));
builder.Services.AddScoped<Erp.UI.Shared.Desktop.State.RecentActivityStore>();
builder.Services.AddHttpClient(BffHttpClients.Direct, client => client.BaseAddress = apiBaseUri);
builder.Services.AddHttpClient(BffHttpClients.Api, client => client.BaseAddress = apiBaseUri).AddHttpMessageHandler<BffTokenHandler>();

builder.Services.AddCascadingAuthenticationState();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "erp.bff";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        // Secure cookies are mandatory in development too: run the Web host with HTTPS.
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        // The ticket outlives the idle timeout on purpose: the server-side session is the
        // authority, so a 1-minute test setting really signs the user out.
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
        options.LoginPath = "/login";
        options.LogoutPath = "/account/logout";
        options.AccessDeniedPath = "/login";
        options.Events.OnValidatePrincipal = async context =>
        {
            var sessionId = context.Principal?.FindFirst(BffTokenProvider.SessionIdClaim)?.Value;
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                context.RejectPrincipal();
                return;
            }

            var store = context.HttpContext.RequestServices.GetRequiredService<IBffSessionStore>();
            if (await store.GetAsync(sessionId, context.HttpContext.RequestAborted) is null)
            {
                context.RejectPrincipal();
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    if (!builder.Configuration.GetValue("Security:Enabled", true))
        options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAssertion(_ => true).Build();
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
if (!app.Configuration.GetValue("Security:Enabled", true))
{
    // ERP-054 development mode: the login page is disabled; send any /login request straight to the shell.
    app.Use(async (context, next) =>
    {
        if (HttpMethods.IsGet(context.Request.Method)
            && string.Equals(context.Request.Path.Value?.TrimEnd('/'), "/login", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Redirect("/");
            return;
        }

        await next(context);
    });
}
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();

// ---------------------------------------------------------------------------
// Account endpoints (static SSR forms; no Blazor circuit needed for sign-in).
// ---------------------------------------------------------------------------
app.MapPost("/account/login", async (HttpContext http, IAntiforgery antiforgery, BffAccountService accounts) =>
{
    if (!app.Configuration.GetValue("Security:Enabled", true))
    {
        return Results.Redirect("/");
    }

    if (!await ValidateAntiforgeryAsync(antiforgery, http))
    {
        return Results.BadRequest("درخواست معتبر نیست.");
    }

    var form = await http.Request.ReadFormAsync(http.RequestAborted);
    var userName = form["userName"].ToString().Trim();
    var password = form["password"].ToString();
    var returnUrl = SafeReturnUrl(form["returnUrl"].ToString());
    if (userName.Length == 0 || password.Length == 0)
    {
        return Results.Redirect(LoginUrl("required", returnUrl));
    }

    var outcome = await accounts.SignInAsync(http, userName, password, returnUrl, http.RequestAborted);
    if (!outcome.Success)
    {
        var error = outcome.Error ?? "invalid";
        var until = outcome.LockedUntil is { } value ? "&until=" + Uri.EscapeDataString(value.ToString("O")) : "";
        return Results.Redirect(LoginUrl(error, returnUrl) + until);
    }

    return Results.Redirect(outcome.MustChangePassword ? "/change-password" : (returnUrl ?? "/"));
}).AllowAnonymous();

app.MapPost("/account/logout", async (HttpContext http, IAntiforgery antiforgery, BffAccountService accounts) =>
{
    if (!await ValidateAntiforgeryAsync(antiforgery, http))
    {
        return Results.BadRequest("درخواست معتبر نیست.");
    }

    await accounts.SignOutAsync(http, revokeRefreshToken: true, http.RequestAborted);
    return Results.Redirect("/login?loggedOut=1");
}).AllowAnonymous();

app.MapPost("/account/change-password", async (HttpContext http, IAntiforgery antiforgery, BffAccountService accounts) =>
{
    if (!await ValidateAntiforgeryAsync(antiforgery, http))
    {
        return Results.BadRequest("درخواست معتبر نیست.");
    }

    if (http.User.Identity?.IsAuthenticated != true)
    {
        return Results.Redirect("/login");
    }

    var form = await http.Request.ReadFormAsync(http.RequestAborted);
    var current = form["currentPassword"].ToString();
    var next = form["newPassword"].ToString();
    var confirm = form["confirmPassword"].ToString();
    if (next != confirm)
    {
        return Results.Redirect("/change-password?error=mismatch");
    }

    if (next.Length == 0)
    {
        return Results.Redirect("/change-password?error=required");
    }

    var result = await accounts.ChangePasswordAsync(http, current, next, http.RequestAborted);
    if (result.Success)
    {
        // The API revokes every refresh token on password change, so this sign-out is local.
        await accounts.SignOutAsync(http, revokeRefreshToken: false, http.RequestAborted);
        return Results.Redirect("/login?changed=1");
    }

    var errorCode = result.ErrorCode switch
    {
        "invalid_current_password" => "current",
        "password_rejected" => "policy",
        _ => "server"
    };
    return Results.Redirect("/change-password?error=" + errorCode);
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static string LoginUrl(string error, string? returnUrl) =>
    "/login?error=" + Uri.EscapeDataString(error) +
    (string.IsNullOrEmpty(returnUrl) ? "" : "&returnUrl=" + Uri.EscapeDataString(returnUrl));

static string? SafeReturnUrl(string? value) =>
    !string.IsNullOrWhiteSpace(value) && value.StartsWith('/') && !value.StartsWith("//", StringComparison.Ordinal) && !value.StartsWith("/\\", StringComparison.Ordinal)
        ? value
        : null;

static async Task<bool> ValidateAntiforgeryAsync(IAntiforgery antiforgery, HttpContext http)
{
    try
    {
        await antiforgery.ValidateRequestAsync(http);
        return true;
    }
    catch (AntiforgeryValidationException)
    {
        return false;
    }
}
