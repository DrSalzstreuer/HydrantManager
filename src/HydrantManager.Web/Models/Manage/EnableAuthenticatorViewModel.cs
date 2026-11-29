using System.ComponentModel.DataAnnotations;

namespace HydrantManager.Web.Models.Manage;

public sealed class EnableAuthenticatorViewModel
{
    public string SharedKey { get; set; } = string.Empty;
    public string AuthenticatorUri { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bitte 6-stelligen Bestätigungscode eingeben.")]
    [StringLength(7, MinimumLength = 6)]
    [DataType(DataType.Text)]
    public string Code { get; set; } = string.Empty;
}
