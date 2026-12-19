using System.Net;
using System.Net.Http.Json;
using Erp.Contracts.Security;
using Erp.Infrastructure.Security;
using Erp.Application.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Erp.Infrastructure.Common.Auditing;
namespace Erp.Api.Tests;

[Collection("API configuration")]
public sealed class DevelopmentBypassTests
{
    [Fact]
    public async Task DisabledSecurityStartsWithOnlyFlagAndUsesFixedIdentityWithoutSecurityServices()
    {
        await using var factory = new ErpApiFactory(omitJwtConfiguration: true) { SecurityEnabled = false };
        using var client = await factory.CreateApiClientAsync();
        using var scope = factory.Services.CreateScope();
        var configuration = factory.Services.GetRequiredService<IConfiguration>();
        Assert.Null(configuration["Security:Jwt:SigningKey"]);
        Assert.Empty(configuration.GetSection("ConnectionStrings").GetChildren());
        Assert.Equal("false", configuration["Security:Enabled"]);
        foreach (var type in new[]
        {
            typeof(SecurityDbContext), typeof(DbContextOptions<SecurityDbContext>),
            typeof(UserManager<ApplicationUser>), typeof(RoleManager<ApplicationRole>),
            typeof(IUserStore<ApplicationUser>), typeof(JwtOptions), typeof(JwtTokenService),
            typeof(IAuthService), typeof(IMeService), typeof(ISessionService),
            typeof(ISecurityAdminService), typeof(IPermissionService), typeof(ISecuritySettings),
            typeof(IRefreshTokenStore), typeof(IPermissionNodeStore), typeof(PermissionNodeService),
            typeof(IDevelopmentAdminResolver), typeof(SecurityBootstrapper)
        })
            Assert.Null(scope.ServiceProvider.GetService(type));
        Assert.Empty(await factory.Services.GetRequiredService<IAuthenticationSchemeProvider>().GetAllSchemesAsync());
        using var response = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeResponse>();
        Assert.Equal(1, me!.Id);
        Assert.Equal("development", me.UserName);
        Assert.Equal("Development administrator", me.DisplayName);
        Assert.False(me.MustChangePassword);
        Assert.Equal(0, me.IdleTimeoutMinutes);
        Assert.Empty(me.PermissionKeys);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        using var second = await client.GetAsync("/api/me");
        Assert.Equal(me.Id, (await second.Content.ReadFromJsonAsync<MeResponse>())!.Id);

        // The interceptor remains available to future business contexts without resolving a security DB.
        var http = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        http.HttpContext = new DefaultHttpContext();
        var nextCalled = false;
        await new Erp.Api.Security.DevelopmentIdentityMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        }, configuration).InvokeAsync(http.HttpContext);
        Assert.True(nextCalled);
        Assert.Equal(me.Id, scope.ServiceProvider.GetRequiredService<SecurityAuditInterceptor>().CurrentUserId);
    }

    [Theory]
    [InlineData("GET", "/api/security/users")]
    [InlineData("POST", "/api/security/users")]
    [InlineData("PUT", "/api/security/users/1")]
    [InlineData("DELETE", "/api/security/users/1")]
    [InlineData("GET", "/api/security/roles")]
    [InlineData("GET", "/api/security/permissions/nodes")]
    [InlineData("GET", "/api/security/settings")]
    [InlineData("GET", "/api/security/audit")]
    [InlineData("GET", "/api/security/sessions")]
    [InlineData("DELETE", "/api/security/sessions/1")]
    [InlineData("POST", "/api/auth/login")]
    [InlineData("POST", "/api/auth/refresh")]
    [InlineData("POST", "/api/auth/logout")]
    [InlineData("POST", "/api/auth/logout-all")]
    [InlineData("POST", "/api/auth/change-password")]
    public async Task DisabledSecurityEndpointsReturnExplicitUnavailableWithoutResolvingServices(string method, string path)
    {
        await using var factory = new ErpApiFactory(omitJwtConfiguration: true) { SecurityEnabled = false };
        using var client = await factory.CreateApiClientAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("security_disabled", await response.Content.ReadAsStringAsync());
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
