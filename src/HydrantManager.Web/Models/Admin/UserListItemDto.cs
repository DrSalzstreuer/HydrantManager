namespace HydrantManager.Web.Models.Admin;

public sealed record UserListItemDto(
    Guid Id,
    string Email,
    string FullName,
    bool IsActive,
    string Roles);
