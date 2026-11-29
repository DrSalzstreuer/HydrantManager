using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Web.Models.Manage;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace HydrantManager.Web.Controllers;

[Authorize]
[Route("Account/Manage/[action]")]
public sealed class ManageController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    UrlEncoder urlEncoder) : Controller
{
    private static readonly CompositeFormat AuthenticatorUriFormat =
        CompositeFormat.Parse("otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6");
    private const string GeneratedRecoveryCodesKey = "GeneratedRecoveryCodes";

    [TempData]
    public string? StatusMessage { get; set; }

    [HttpGet]
    [HttpGet("/Account/Manage")]
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel
        {
            Email = user.Email ?? user.UserName ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            PhoneNumber = await userManager.GetPhoneNumberAsync(user),
            StatusMessage = StatusMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        model.Email = user.Email ?? user.UserName ?? string.Empty;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var currentPhone = await userManager.GetPhoneNumberAsync(user);
        if (!string.Equals(model.PhoneNumber, currentPhone, StringComparison.Ordinal))
        {
            var setPhoneResult = await userManager.SetPhoneNumberAsync(user, model.PhoneNumber);
            if (!setPhoneResult.Succeeded)
            {
                AddIdentityErrors(setPhoneResult);
                return View(model);
            }
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            AddIdentityErrors(updateResult);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Dein Profil wurde aktualisiert.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Password()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new ChangePasswordViewModel
        {
            HasPassword = await userManager.HasPasswordAsync(user),
            StatusMessage = StatusMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(ChangePasswordViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var hasPassword = await userManager.HasPasswordAsync(user);
        model.HasPassword = hasPassword;

        if (hasPassword && string.IsNullOrWhiteSpace(model.OldPassword))
        {
            ModelState.AddModelError(nameof(model.OldPassword), "Bitte gib dein aktuelles Passwort ein.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = hasPassword
            ? await userManager.ChangePasswordAsync(user, model.OldPassword!, model.NewPassword)
            : await userManager.AddPasswordAsync(user, model.NewPassword);

        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        StatusMessage = hasPassword
            ? "Dein Passwort wurde geändert."
            : "Ein lokales Passwort wurde festgelegt.";

        return RedirectToAction(nameof(Password));
    }

    [HttpGet]
    public async Task<IActionResult> TwoFactor()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
        var generatedCodes = TempData[GeneratedRecoveryCodesKey] is string rawCodes && !string.IsNullOrWhiteSpace(rawCodes)
            ? rawCodes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];

        return View(new TwoFactorOverviewViewModel
        {
            HasAuthenticator = !string.IsNullOrWhiteSpace(unformattedKey),
            Is2faEnabled = await userManager.GetTwoFactorEnabledAsync(user),
            RecoveryCodesLeft = await userManager.CountRecoveryCodesAsync(user),
            GeneratedRecoveryCodes = generatedCodes,
            StatusMessage = StatusMessage
        });
    }

    [HttpGet]
    public async Task<IActionResult> EnableAuthenticator()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var model = await BuildEnableAuthenticatorModelAsync(user);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnableAuthenticator(EnableAuthenticatorViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var refreshed = await BuildEnableAuthenticatorModelAsync(user);
            refreshed.Code = model.Code;
            return View(refreshed);
        }

        var verificationCode = model.Code
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        var isValid = await userManager.VerifyTwoFactorTokenAsync(
            user,
            userManager.Options.Tokens.AuthenticatorTokenProvider,
            verificationCode);

        if (!isValid)
        {
            ModelState.AddModelError(nameof(model.Code), "Der Bestätigungscode ist ungültig.");
            var refreshed = await BuildEnableAuthenticatorModelAsync(user);
            refreshed.Code = model.Code;
            return View(refreshed);
        }

        await userManager.SetTwoFactorEnabledAsync(user, true);

        if (await userManager.CountRecoveryCodesAsync(user) == 0)
        {
            var recoveryCodes = (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))?.ToArray() ?? [];
            TempData[GeneratedRecoveryCodesKey] = string.Join('\n', recoveryCodes);
        }

        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Die Zwei-Faktor-Authentifizierung (TOTP) ist jetzt aktiv.";
        return RedirectToAction(nameof(TwoFactor));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Disable2fa()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var disableResult = await userManager.SetTwoFactorEnabledAsync(user, false);
        if (!disableResult.Succeeded)
        {
            StatusMessage = "Fehler: Zwei-Faktor-Authentifizierung konnte nicht deaktiviert werden.";
            return RedirectToAction(nameof(TwoFactor));
        }

        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Die Zwei-Faktor-Authentifizierung wurde deaktiviert.";
        return RedirectToAction(nameof(TwoFactor));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateRecoveryCodes()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!await userManager.GetTwoFactorEnabledAsync(user))
        {
            StatusMessage = "Bitte aktiviere zuerst die Zwei-Faktor-Authentifizierung.";
            return RedirectToAction(nameof(TwoFactor));
        }

        var recoveryCodes = (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))?.ToArray() ?? [];
        TempData[GeneratedRecoveryCodesKey] = string.Join('\n', recoveryCodes);
        StatusMessage = "Neue Wiederherstellungscodes wurden generiert. Bitte sicher aufbewahren.";
        return RedirectToAction(nameof(TwoFactor));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetAuthenticator()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        await userManager.SetTwoFactorEnabledAsync(user, false);
        await userManager.ResetAuthenticatorKeyAsync(user);
        await signInManager.RefreshSignInAsync(user);

        StatusMessage = "Der Authenticator-Schlüssel wurde zurückgesetzt. Bitte richte deine Authenticator-App neu ein.";
        return RedirectToAction(nameof(EnableAuthenticator));
    }

    [HttpGet]
    public async Task<IActionResult> Passkeys()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var passkeys = await userManager.GetPasskeysAsync(user);
        var items = passkeys
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PasskeyItemViewModel(
                WebEncoders.Base64UrlEncode(p.CredentialId),
                string.IsNullOrWhiteSpace(p.Name) ? "Unbenannter Passkey" : p.Name,
                p.CreatedAt))
            .ToList();

        return View(new PasskeysViewModel
        {
            Passkeys = items,
            StatusMessage = StatusMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PasskeyCreationOptions()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var userName = user.UserName ?? user.Email ?? user.Id.ToString();
        var displayName = string.IsNullOrWhiteSpace(user.FullName) ? userName : user.FullName;

        var optionsJson = await signInManager.MakePasskeyCreationOptionsAsync(new PasskeyUserEntity
        {
            Id = user.Id.ToString(),
            Name = userName,
            DisplayName = displayName
        });

        return Content(optionsJson, "application/json");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterPasskey([FromBody] PasskeyRegistrationRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.CredentialJson))
        {
            return BadRequest(new { error = "Leere Passkey-Antwort erhalten." });
        }

        var attestation = await signInManager.PerformPasskeyAttestationAsync(request.CredentialJson);
        if (!attestation.Succeeded)
        {
            return BadRequest(new { error = attestation.Failure?.Message ?? "Passkey konnte nicht verifiziert werden." });
        }

        attestation.Passkey.Name = string.IsNullOrWhiteSpace(request.Name)
            ? $"Passkey ({DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)})"
            : request.Name.Trim();

        var addResult = await userManager.AddOrUpdatePasskeyAsync(user, attestation.Passkey);
        if (!addResult.Succeeded)
        {
            return BadRequest(new
            {
                error = string.Join("; ", addResult.Errors.Select(e => e.Description))
            });
        }

        StatusMessage = $"Passkey „{attestation.Passkey.Name}“ wurde gespeichert.";
        return Ok(new { succeeded = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemovePasskey([FromForm] string credentialIdBase64Url)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (string.IsNullOrWhiteSpace(credentialIdBase64Url))
        {
            StatusMessage = "Fehler: Ungültige Passkey-ID.";
            return RedirectToAction(nameof(Passkeys));
        }

        try
        {
            var credentialId = WebEncoders.Base64UrlDecode(credentialIdBase64Url);
            var removeResult = await userManager.RemovePasskeyAsync(user, credentialId);
            StatusMessage = removeResult.Succeeded
                ? "Der Passkey wurde entfernt."
                : $"Fehler: {string.Join("; ", removeResult.Errors.Select(e => e.Description))}";
        }
        catch (FormatException)
        {
            StatusMessage = "Fehler: Passkey-ID konnte nicht dekodiert werden.";
        }

        return RedirectToAction(nameof(Passkeys));
    }

    [HttpGet]
    public async Task<IActionResult> ExternalLogins()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var currentLogins = (await userManager.GetLoginsAsync(user)).ToList();
        var schemes = await signInManager.GetExternalAuthenticationSchemesAsync();
        var otherLogins = schemes
            .Where(auth => currentLogins.All(login => auth.Name != login.LoginProvider))
            .ToList();

        return View(new ExternalLoginsViewModel
        {
            CurrentLogins = currentLogins,
            OtherLogins = otherLogins,
            ShowRemoveButton = user.PasswordHash is not null || currentLogins.Count > 1,
            StatusMessage = StatusMessage
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LinkLogin(string provider)
    {
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        var redirectUrl = Url.Action(nameof(LinkLoginCallback));
        var properties = signInManager.ConfigureExternalAuthenticationProperties(
            provider,
            redirectUrl,
            userManager.GetUserId(User));

        return Challenge(properties, provider);
    }

    [HttpGet]
    public async Task<IActionResult> LinkLoginCallback()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var info = await signInManager.GetExternalLoginInfoAsync(user.Id.ToString());
        if (info is null)
        {
            StatusMessage = "Fehler: Die externe Anmeldung konnte nicht verknüpft werden.";
            return RedirectToAction(nameof(ExternalLogins));
        }

        var result = await userManager.AddLoginAsync(user, info);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        StatusMessage = result.Succeeded
            ? $"{info.ProviderDisplayName ?? info.LoginProvider} wurde erfolgreich verknüpft."
            : $"Fehler: {string.Join("; ", result.Errors.Select(e => e.Description))}";

        return RedirectToAction(nameof(ExternalLogins));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveLogin(string loginProvider, string providerKey)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await userManager.RemoveLoginAsync(user, loginProvider, providerKey);
        if (!result.Succeeded)
        {
            StatusMessage = $"Fehler: {string.Join("; ", result.Errors.Select(e => e.Description))}";
            return RedirectToAction(nameof(ExternalLogins));
        }

        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Die externe Verknüpfung wurde entfernt.";
        return RedirectToAction(nameof(ExternalLogins));
    }

    private async Task<EnableAuthenticatorViewModel> BuildEnableAuthenticatorModelAsync(ApplicationUser user)
    {
        var unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(unformattedKey))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await userManager.GetAuthenticatorKeyAsync(user) ?? string.Empty;
        }

        var email = await userManager.GetEmailAsync(user) ?? user.UserName ?? "user";
        var authenticatorUri = string.Format(
            CultureInfo.InvariantCulture,
            AuthenticatorUriFormat,
            urlEncoder.Encode("HydrantManager"),
            urlEncoder.Encode(email),
            unformattedKey);

        return new EnableAuthenticatorViewModel
        {
            SharedKey = FormatKey(unformattedKey),
            AuthenticatorUri = authenticatorUri
        };
    }

    private static string FormatKey(string unformattedKey)
    {
        var result = new StringBuilder();
        var currentPosition = 0;

        while (currentPosition + 4 < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition, 4)).Append(' ');
            currentPosition += 4;
        }

        if (currentPosition < unformattedKey.Length)
        {
            result.Append(unformattedKey.AsSpan(currentPosition));
        }

        return result.ToString().ToLowerInvariant();
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
