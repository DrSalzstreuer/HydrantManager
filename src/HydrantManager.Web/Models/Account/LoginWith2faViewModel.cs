using System.ComponentModel.DataAnnotations;

namespace HydrantManager.Web.Models.Account;

public sealed class LoginWith2faViewModel
{
    [Required(ErrorMessage = "Bitte Authenticator-Code eingeben.")]
    [StringLength(7, MinimumLength = 6)]
    [DataType(DataType.Text)]
    public string TwoFactorCode { get; set; } = string.Empty;

    public bool RememberMachine { get; set; }
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
