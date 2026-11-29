using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace HydrantManager.Web.Models.Manage;

public sealed class ExternalLoginsViewModel
{
    public IReadOnlyList<UserLoginInfo> CurrentLogins { get; set; } = [];
    public IReadOnlyList<AuthenticationScheme> OtherLogins { get; set; } = [];
    public bool ShowRemoveButton { get; set; }
    public string? StatusMessage { get; set; }
}
