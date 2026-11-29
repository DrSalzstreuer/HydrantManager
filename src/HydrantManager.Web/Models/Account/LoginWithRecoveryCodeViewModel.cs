using System.ComponentModel.DataAnnotations;

namespace HydrantManager.Web.Models.Account;

public sealed class LoginWithRecoveryCodeViewModel
{
    [Required(ErrorMessage = "Bitte Wiederherstellungscode eingeben.")]
    [DataType(DataType.Text)]
    public string RecoveryCode { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
