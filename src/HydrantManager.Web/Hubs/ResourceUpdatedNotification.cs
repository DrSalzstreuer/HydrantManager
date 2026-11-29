namespace HydrantManager.Web.Hubs;

public readonly record struct ResourceUpdatedNotification(string ResourceKey, string UpdatedBy);
