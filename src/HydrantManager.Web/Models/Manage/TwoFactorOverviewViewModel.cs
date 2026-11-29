namespace HydrantManager.Web.Models.Manage;

public sealed class TwoFactorOverviewViewModel
{
    public bool HasAuthenticator { get; set; }
    public bool Is2faEnabled { get; set; }
    public int RecoveryCodesLeft { get; set; }
    public IReadOnlyList<string> GeneratedRecoveryCodes { get; set; } = [];
    public string? StatusMessage { get; set; }
}
