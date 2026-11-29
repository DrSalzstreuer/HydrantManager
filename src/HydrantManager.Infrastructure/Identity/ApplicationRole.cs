using Microsoft.AspNetCore.Identity;

namespace HydrantManager.Infrastructure.Identity;

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
    }

    public ApplicationRole(string roleName, string? description = null) : base(roleName)
    {
        Description = description;
    }

    public string? Description { get; set; }
}
