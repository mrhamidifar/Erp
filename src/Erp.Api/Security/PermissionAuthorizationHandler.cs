using System.Security.Claims;
using Erp.Application.Security;
using Microsoft.AspNetCore.Authorization;

namespace Erp.Api.Security;

public sealed class PermissionAuthorizationHandler(IPermissionService permissions) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.FindFirstValue("sub") is { } raw && Guid.TryParse(raw, out var userId)
            && await permissions.HasAsync(userId, requirement.Key))
        {
            context.Succeed(requirement);
        }
    }
}
