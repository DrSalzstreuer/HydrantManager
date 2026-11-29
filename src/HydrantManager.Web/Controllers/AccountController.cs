using System.Security.Claims;
using HydrantManager.Application.Common.Security;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HydrantManager.Web.Controllers;

[Route("Account/[action]")]
public sealed class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirectOrHome(returnUrl);
        }

        var externalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl,
            ExternalLogins = externalLogins
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.ExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is not null && !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Dieses Benutzerkonto ist deaktiviert.");
            model.ExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return LocalRedirectOrHome(model.ReturnUrl);
        }

        if (result.RequiresTwoFactor)
        {
            return RedirectToAction(nameof(LoginWith2fa), new
            {
                returnUrl = model.ReturnUrl,
                rememberMe = model.RememberMe
            });
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Dieses Konto ist vorübergehend gesperrt. Bitte versuche es später erneut.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Ungültige Anmeldedaten.");
        }

        model.ExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> LoginWith2fa(bool rememberMe, string? returnUrl = null)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        return View(new LoginWith2faViewModel
        {
            RememberMe = rememberMe,
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginWith2fa(LoginWith2faViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Die Zwei-Faktor-Sitzung ist abgelaufen. Bitte melde dich erneut an.");
            return View(model);
        }

        var authenticatorCode = model.TwoFactorCode
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        var result = await signInManager.TwoFactorAuthenticatorSignInAsync(
            authenticatorCode,
            model.RememberMe,
            model.RememberMachine);

        if (result.Succeeded)
        {
            return LocalRedirectOrHome(model.ReturnUrl);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Dieses Konto ist vorübergehend gesperrt.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Ungültiger Authenticator-Code.");
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> LoginWithRecoveryCode(string? returnUrl = null)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        return View(new LoginWithRecoveryCodeViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginWithRecoveryCode(LoginWithRecoveryCodeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Die Anmeldesitzung ist abgelaufen. Bitte melde dich erneut an.");
            return View(model);
        }

        var recoveryCode = model.RecoveryCode.Replace(" ", string.Empty, StringComparison.Ordinal);
        var result = await signInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);

        if (result.Succeeded)
        {
            return LocalRedirectOrHome(model.ReturnUrl);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Dieses Konto ist vorübergehend gesperrt.");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "Ungültiger Wiederherstellungscode.");
        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Action(nameof(ExternalLoginCallback), new { returnUrl });
        var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        if (!string.IsNullOrWhiteSpace(remoteError))
        {
            ModelState.AddModelError(string.Empty, $"Fehler des externen Anbieters: {remoteError}");
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var signInResult = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider,
            info.ProviderKey,
            isPersistent: false,
            bypassTwoFactor: true);

        if (signInResult.Succeeded)
        {
            return LocalRedirectOrHome(returnUrl);
        }

        if (signInResult.IsLockedOut)
        {
            return RedirectToAction(nameof(AccessDenied));
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(email))
        {
            var existingUser = await userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                if (!existingUser.IsActive)
                {
                    return RedirectToAction(nameof(AccessDenied));
                }

                var linkResult = await userManager.AddLoginAsync(existingUser, info);
                if (linkResult.Succeeded)
                {
                    await signInManager.SignInAsync(existingUser, isPersistent: false, info.LoginProvider);
                    return LocalRedirectOrHome(returnUrl);
                }
            }
        }

        var givenName = info.Principal.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty;
        var surname = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? string.Empty;

        return View("ExternalLoginConfirmation", new ExternalLoginConfirmationViewModel
        {
            Email = email,
            FirstName = givenName,
            LastName = surname,
            ProviderDisplayName = info.ProviderDisplayName ?? info.LoginProvider,
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExternalLoginConfirmation(ExternalLoginConfirmationViewModel model)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            return RedirectToAction(nameof(Login), new { returnUrl = model.ReturnUrl });
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(user);
        if (createResult.Succeeded)
        {
            await userManager.AddToRoleAsync(user, SystemRoles.Viewer);
            var addLoginResult = await userManager.AddLoginAsync(user, info);
            if (addLoginResult.Succeeded)
            {
                await signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);
                return LocalRedirectOrHome(model.ReturnUrl);
            }

            AddIdentityErrors(addLoginResult);
        }
        else
        {
            AddIdentityErrors(createResult);
        }

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyRequestOptions()
    {
        var optionsJson = await signInManager.MakePasskeyRequestOptionsAsync(user: null);
        return Content(optionsJson, "application/json");
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyLogin([FromBody] PasskeyLoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CredentialJson))
        {
            return BadRequest(new { error = "Leere Passkey-Antwort erhalten." });
        }

        var result = await signInManager.PasskeySignInAsync(request.CredentialJson);
        if (result.Succeeded)
        {
            var redirectUrl = !string.IsNullOrWhiteSpace(request.ReturnUrl) && Url.IsLocalUrl(request.ReturnUrl)
                ? request.ReturnUrl
                : "/";
            return Ok(new { redirectUrl });
        }

        if (result.IsLockedOut)
        {
            return Unauthorized(new { error = "Dieses Konto ist vorübergehend gesperrt." });
        }

        return Unauthorized(new { error = "Passkey-Anmeldung fehlgeschlagen." });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private LocalRedirectResult LocalRedirectOrHome(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return LocalRedirect("/");
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
