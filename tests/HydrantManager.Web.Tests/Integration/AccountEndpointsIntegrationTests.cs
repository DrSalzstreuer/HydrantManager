using System.Net;
using HydrantManager.Web.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using Xunit;

namespace HydrantManager.Web.Tests.Integration;

public sealed class AccountEndpointsIntegrationTests(HydrantManagerWebApplicationFactory factory)
    : IClassFixture<HydrantManagerWebApplicationFactory>
{
    /// <summary>Prüft, ob GET /Account/Login das Anmeldeformular inkl. Passkey-Button und Anti-Forgery-Token liefert.</summary>
    [Fact(DisplayName = "Liefert auf GET /Account/Login das Anmeldeformular inkl. Passkey-Option")]
    public async Task Login_Should_Return_Ok_With_Passkey_Option()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/Account/Login");
        var html = await response.Content.ReadAsStringAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("Anmeldung am HydrantManager");
        html.ShouldContain("hm-passkey-login-btn");
        html.ShouldContain("__RequestVerificationToken");
    }

    /// <summary>Prüft, ob ein anonymer Zugriff auf /Account/Manage zum Login weitergeleitet wird.</summary>
    [Fact(DisplayName = "Leitet anonyme Zugriffe auf /Account/Manage zum Login weiter")]
    public async Task Manage_Should_Redirect_Anonymous_User_To_Login()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Account/Manage");

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location?.ToString().ShouldContain("/Account/Login");
    }
}
