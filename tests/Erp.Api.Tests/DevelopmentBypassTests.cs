using System.Net;
using System.Net.Http.Json;
using Erp.Contracts.Security;
using Erp.Infrastructure.Security;
using Erp.Application.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp.Api.Tests;

public sealed class DevelopmentBypassTests
{
    [Fact]
    public async Task DisabledSecurityUsesExistingAdminWithoutTokensOrPasswordGate()
    {
        await using var factory = new ErpApiFactory(omitJwtConfiguration: true) { SecurityEnabled = false };
        using var client = await factory.CreateApiClientAsync();
        using var scope = factory.Services.CreateScope();
        Assert.Null(factory.Services.GetRequiredService<IConfiguration>()["Security:Jwt:SigningKey"]);
        Assert.Null(scope.ServiceProvider.GetService<JwtOptions>());
        Assert.Null(scope.ServiceProvider.GetService<JwtTokenService>());
        Assert.Null(scope.ServiceProvider.GetService<IAuthService>());
        Assert.Empty(await factory.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetAllSchemesAsync());
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = new ApplicationUser { UserName = SecurityBootstrapper.AdminUserName, DisplayName = "Existing administrator", IsActive = true, MustChangePassword = true };
        Assert.True((await users.CreateAsync(admin)).Succeeded);
        Assert.True((await users.AddToRoleAsync(admin, "administrator")).Succeeded);
        using var response = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeResponse>();
        Assert.Equal(admin.Id, me!.Id);
        Assert.Equal(admin.DisplayName, me.DisplayName);
        Assert.True(me.MustChangePassword); // persisted state is not changed by the bypass
        // Remove the role's grants in the isolated test DB: bypass must not rely on admin permissions.
        var db = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        db.RolePermissions.RemoveRange(db.RolePermissions);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/security/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/security/sessions")).StatusCode);
        Assert.Empty(await users.GetLoginsAsync(admin));
        foreach (var endpoint in new[] { "login", "refresh", "logout", "logout-all", "change-password" })
        {
            using var disabled = await client.PostAsJsonAsync($"/api/auth/{endpoint}", new { });
            Assert.Equal(HttpStatusCode.ServiceUnavailable, disabled.StatusCode);
            Assert.Contains("security_disabled", await disabled.Content.ReadAsStringAsync());
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public async Task EnabledOrMissingFlagRejectsAnonymous(bool? enabled)
    {
        await using var factory = new ErpApiFactory { SecurityEnabled = enabled };
        using var client = await factory.CreateApiClientAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/security/users")).StatusCode);
    }

    [Fact]
    public async Task MissingAdminFailsClosedInsteadOfInventingIdentity()
    {
        await using var factory = new ErpApiFactory { SecurityEnabled = false };
        using var client = await factory.CreateApiClientAsync();
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/me")).StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public async Task EnabledOrMissingFlagStillRequiresSigningKey(bool? enabled)
    {
        await using var factory = new ErpApiFactory(omitJwtConfiguration: true) { SecurityEnabled = enabled };
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => factory.CreateApiClientAsync());
        Assert.Contains("Security:Jwt:SigningKey", exception.Message);
    }
}
