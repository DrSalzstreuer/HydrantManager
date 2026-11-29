using System.ComponentModel.DataAnnotations;

namespace HydrantManager.Web.Models.Manage;

public sealed class ChangePasswordViewModel
{
    public bool HasPassword { get; set; }

    [DataType(DataType.Password)]
    public string? OldPassword { get; set; }

    [Required(ErrorMessage = "Bitte neues Passwort eingeben.")]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Die Passwörter stimmen nicht überein.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? StatusMessage { get; set; }
}
