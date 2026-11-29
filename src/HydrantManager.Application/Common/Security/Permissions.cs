namespace HydrantManager.Application.Common.Security;

public static class Permissions
{
    public const string ClaimType = "permission";

    public static class Hydrants
    {
        public const string Read = "Hydrants.Read";
        public const string Create = "Hydrants.Create";
        public const string Update = "Hydrants.Update";
        public const string Delete = "Hydrants.Delete";
    }

    public static class Routes
    {
        public const string Read = "Routes.Read";
        public const string Manage = "Routes.Manage";
        public const string Execute = "Routes.Execute";
    }

    public static class Inspections
    {
        public const string Read = "Inspections.Read";
        public const string Create = "Inspections.Create";
        public const string Submit = "Inspections.Submit";
        public const string Export = "Inspections.Export";
    }

    public static class MaintenancePlans
    {
        public const string Manage = "MaintenancePlans.Manage";
    }

    public static class Users
    {
        public const string Manage = "Users.Manage";
    }

    public static class Roles
    {
        public const string Manage = "Roles.Manage";
    }

    public static readonly IReadOnlyList<string> All =
    [
        Hydrants.Read,
        Hydrants.Create,
        Hydrants.Update,
        Hydrants.Delete,
        Routes.Read,
        Routes.Manage,
        Routes.Execute,
        Inspections.Read,
        Inspections.Create,
        Inspections.Submit,
        Inspections.Export,
        MaintenancePlans.Manage,
        Users.Manage,
        Roles.Manage
    ];

    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> RoleDefaultPermissions =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [SystemRoles.Admin] = All,
            [SystemRoles.RoutePlanner] =
            [
                Hydrants.Read,
                Hydrants.Create,
                Hydrants.Update,
                Routes.Read,
                Routes.Manage,
                Routes.Execute,
                Inspections.Read,
                Inspections.Export,
                MaintenancePlans.Manage
            ],
            [SystemRoles.Inspector] =
            [
                Hydrants.Read,
                Hydrants.Update,
                Routes.Read,
                Routes.Execute,
                Inspections.Read,
                Inspections.Create,
                Inspections.Submit,
                Inspections.Export
            ],
            [SystemRoles.Viewer] =
            [
                Hydrants.Read,
                Routes.Read,
                Inspections.Read
            ]
        };
}
