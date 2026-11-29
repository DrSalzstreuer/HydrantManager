using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;

namespace HydrantManager.Web.Models.Account;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Bitte E-Mail-Adresse angeben.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bitte Passwort eingeben.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
    public IReadOnlyList<AuthenticationScheme> ExternalLogins { get; set; } = [];
}
