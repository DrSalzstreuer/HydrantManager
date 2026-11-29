using Microsoft.AspNetCore.Authorization;

namespace HydrantManager.Web.Infrastructure.Authorization;

public sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
