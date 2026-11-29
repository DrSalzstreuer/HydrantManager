using System.ComponentModel.DataAnnotations;

namespace HydrantManager.Web.Models.Account;

public sealed class ExternalLoginConfirmationViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    public string ProviderDisplayName { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}
