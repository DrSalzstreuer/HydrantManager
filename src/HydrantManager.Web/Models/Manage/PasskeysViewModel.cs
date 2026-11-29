namespace HydrantManager.Web.Models.Manage;

public sealed class PasskeysViewModel
{
    public IReadOnlyList<PasskeyItemViewModel> Passkeys { get; set; } = [];
    public string? StatusMessage { get; set; }
}
