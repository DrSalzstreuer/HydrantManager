namespace HydrantManager.Infrastructure.Persistence;

public static class DatabaseSchemas
{
    // Heimdall
    public const string Identity = "identity";
    public const string Tenants = "tenants";
    public const string Security = "security";

    // Yggdrasil
    public const string Hydrants = "hydrants";
    public const string Maintenance = "maintenance";
    public const string Inspections = "inspections";
    public const string Preferences = "preferences";
    public const string History = "history";

    // Munin
    public const string Audit = "audit";
    public const string Access = "access";
    public const string Timeline = "timeline";

    // Hugin
    public const string Hangfire = "hangfire";
    public const string Mail = "mail";
    public const string Jobs = "jobs";
}
