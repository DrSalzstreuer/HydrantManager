using System.ComponentModel.DataAnnotations;

namespace HydrantManager.Web.Models.Manage;

public sealed class ProfileViewModel
{
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bitte Vorname angeben.")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bitte Nachname angeben.")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Phone]
    public string? PhoneNumber { get; set; }

    public string? StatusMessage { get; set; }
}
