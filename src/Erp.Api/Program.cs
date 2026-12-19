using Erp.Api.Security;
using Erp.Api.Sales;
using Erp.Api.Ui;
using Erp.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpSecurity(builder.Configuration);
Erp.Infrastructure.Sales.SalesRegistration.AddSales(builder.Services, builder.Configuration);
Erp.Infrastructure.Ui.UiPreferencesRegistration.AddUiPreferences(builder.Services, builder.Configuration);
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

var securityEnabled = builder.Configuration.GetValue("Security:Enabled", true);
if (securityEnabled)
{
    var jwt = JwtOptions.FromConfiguration(builder.Configuration);
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.CreateSigningKey(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { code = "unauthorized", message = "Authentication is required." });
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { code = "forbidden", message = "The user lacks the required permission." });
            }
        };
    });
}
else
{
    builder.Services.AddAuthentication();
}

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});
if (securityEnabled)
{
    builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
    builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
}

var app = builder.Build();

app.UseMiddleware<SecurityExceptionMiddleware>();
app.UseMiddleware<Erp.Api.Sales.SalesExceptionMiddleware>();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseMiddleware<DevelopmentIdentityMiddleware>();
app.UseMiddleware<MustChangePasswordMiddleware>();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapAdminEndpoints();
app.MapSalesEndpoints();
app.MapUiPreferencesEndpoints();

if (app.Configuration.GetValue("Security:Enabled", true) && app.Configuration.GetValue("Security:BootstrapOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var bootstrapper = scope.ServiceProvider.GetRequiredService<SecurityBootstrapper>();
    await bootstrapper.InitializeAsync(app.Configuration.GetValue("Security:ApplyMigrationsOnStartup", false));
}

await app.RunAsync();

public partial class Program
{
}
