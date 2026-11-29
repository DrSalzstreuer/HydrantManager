namespace HydrantManager.Web.Hubs;

public readonly record struct ActiveEditorInfo(string UserName, DateTimeOffset StartedAtUtc);
