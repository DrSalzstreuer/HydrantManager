namespace HydrantManager.Application.Common.Security;

public static class SystemRoles
{
    public const string Admin = "Admin";
    public const string RoutePlanner = "RoutePlanner";
    public const string Inspector = "Inspector";
    public const string Viewer = "Viewer";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        RoutePlanner,
        Inspector,
        Viewer
    ];
}
