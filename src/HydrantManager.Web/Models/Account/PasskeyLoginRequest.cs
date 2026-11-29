namespace HydrantManager.Web.Models.Account;

public sealed record PasskeyLoginRequest(string CredentialJson, string? ReturnUrl = null);
