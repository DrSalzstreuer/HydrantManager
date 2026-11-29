namespace HydrantManager.Web.Models.Manage;

public sealed record PasskeyItemViewModel(
    string CredentialIdBase64Url,
    string Name,
    DateTimeOffset CreatedAt);
