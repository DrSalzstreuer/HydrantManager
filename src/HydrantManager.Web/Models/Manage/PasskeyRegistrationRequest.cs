namespace HydrantManager.Web.Models.Manage;

public sealed record PasskeyRegistrationRequest(string CredentialJson, string? Name = null);
