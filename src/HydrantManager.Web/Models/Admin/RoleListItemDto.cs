namespace HydrantManager.Web.Models.Admin;

public sealed record RoleListItemDto(
    Guid Id,
    string Name,
    string? Description,
    int PermissionCount,
    string PermissionsSummary);
