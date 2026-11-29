using System.Security.Claims;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Common.Security;
using Microsoft.AspNetCore.Components.Authorization;

namespace HydrantManager.Web.Infrastructure.Services;

public sealed class CurrentUserService(
    IHttpContextAccessor httpContextAccessor,
    AuthenticationStateProvider? authenticationStateProvider = null) : ICurrentUserService
{
    private ClaimsPrincipal? User
    {
        get
        {
            var httpUser = httpContextAccessor.HttpContext?.User;
            if (httpUser?.Identity?.IsAuthenticated == true)
            {
                return httpUser;
            }

            if (authenticationStateProvider is not null)
            {
                var task = authenticationStateProvider.GetAuthenticationStateAsync();
                if (task.IsCompletedSuccessfully)
                {
                    return task.Result.User;
                }
            }

            return httpUser;
        }
    }

    public Guid? UserId
    {
        get
        {
            var raw = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? UserName => User?.Identity?.Name;
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public bool HasPermission(string permission) =>
        IsAuthenticated &&
        (User!.IsInRole(SystemRoles.Admin) || User.HasClaim(Permissions.ClaimType, permission));
}
