using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using HydrantManager.Application.Common.Security;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Enums;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Web.Controllers.Api;
using HydrantManager.Web.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace HydrantManager.Web.Tests.Integration;

public sealed partial class HydrantsHistoryApiIntegrationTests(HydrantManagerWebApplicationFactory factory)
    : IClassFixture<HydrantManagerWebApplicationFactory>
{
    [GeneratedRegex(@"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""")]
    private static partial Regex AntiForgeryTokenRegex();

    /// <summary>Prüft, ob anonyme Anfragen an GET /api/hydrants/{id}/history abgewiesen werden.</summary>
    [Fact(DisplayName = "Verweigert anonymen Zugriff auf GET /api/hydrants/{id}/history")]
    public async Task GetHistoryShouldRejectAnonymousRequest()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync($"/api/hydrants/{Guid.NewGuid()}/history");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>Prüft, ob ein autorisierter Benutzer über GET /api/hydrants/{id}/history und /as-of alle Temporal-Versionen aus LocalDB erhält.</summary>
    [Fact(DisplayName = "Liefert vollständige Temporal-Historie und TemporalAsOf-Snapshot über REST-API gegen LocalDB")]
    public async Task GetHistoryAndAsOfShouldReturnTemporalVersionsForAuthorizedUser()
    {
        var email = $"history-test-{Guid.NewGuid():N}@hydrantmanager.local";
        const string password = "HistoryTest123!";

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Historie",
                LastName = "Tester",
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            var createUserResult = await userManager.CreateAsync(user, password);
            createUserResult.Succeeded.ShouldBeTrue();
            var addRoleResult = await userManager.AddToRoleAsync(user, SystemRoles.Admin);
            addRoleResult.Succeeded.ShouldBeTrue();
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginGet = await client.GetAsync("/Account/Login");
        loginGet.EnsureSuccessStatusCode();
        var loginHtml = await loginGet.Content.ReadAsStringAsync();
        var loginTokenMatch = AntiForgeryTokenRegex().Match(loginHtml);
        loginTokenMatch.Success.ShouldBeTrue();

        using var loginContent = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("Email", email),
            new KeyValuePair<string, string>("Password", password),
            new KeyValuePair<string, string>("__RequestVerificationToken", loginTokenMatch.Groups[1].Value)
        ]);
        var loginPost = await client.PostAsync("/Account/Login", loginContent);
        loginPost.StatusCode.ShouldBe(HttpStatusCode.Redirect);

        // Authentifiziertes Anti-Forgery-Token für schreibende API-Endpunkte abrufen
        var manageGet = await client.GetAsync("/Account/Manage");
        manageGet.EnsureSuccessStatusCode();
        var manageHtml = await manageGet.Content.ReadAsStringAsync();
        var apiTokenMatch = AntiForgeryTokenRegex().Match(manageHtml);
        apiTokenMatch.Success.ShouldBeTrue();
        client.DefaultRequestHeaders.Add("RequestVerificationToken", apiTokenMatch.Groups[1].Value);

        var hydrantNumber = $"UH-{Guid.NewGuid():N}"[..12];
        var createResponse = await client.PostAsJsonAsync(
            "/api/hydrants",
            new CreateHydrantRequest(
                hydrantNumber,
                HydrantType.Underground,
                HydrantStatus.Operational,
                52.520008m,
                13.404954m,
                100,
                1600,
                "Initialstraße 1",
                "Gehweg",
                "Erste Version"));
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var created = await createResponse.Content.ReadFromJsonAsync<HydrantDto>();
        created.ShouldNotBeNull();

        await Task.Delay(50);
        var afterCreateUtc = DateTimeOffset.UtcNow;
        await Task.Delay(50);

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/hydrants/{created.Id}",
            new UpdateHydrantRequest(
                hydrantNumber,
                HydrantType.Underground,
                HydrantStatus.Defect,
                52.520008m,
                13.404954m,
                100,
                1600,
                "Aktualisierte Straße 2",
                "Gehweg",
                "Defekt erkannt",
                created.RowVersion));
        updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var historyResponse = await client.GetAsync($"/api/hydrants/{created.Id}/history");
        historyResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var entries = await historyResponse.Content.ReadFromJsonAsync<List<HydrantHistoryEntryDto>>();
        entries.ShouldNotBeNull();
        entries.Count.ShouldBe(2);

        entries[0].ChangeKind.ShouldBe(HydrantHistoryChangeKind.Updated);
        entries[0].IsCurrent.ShouldBeTrue();
        entries[0].ChangedBy.ShouldBe(email);
        entries[0].UpdatedBy.ShouldBe(email);
        entries[0].Status.ShouldBe(HydrantStatus.Defect);
        entries[0].Street.ShouldBe("Aktualisierte Straße 2");
        entries[0].ChangedFields.Select(f => f.FieldName).ShouldContain("Status");
        entries[0].ChangedFields.Select(f => f.FieldName).ShouldContain("Street");

        entries[1].ChangeKind.ShouldBe(HydrantHistoryChangeKind.Created);
        entries[1].IsCurrent.ShouldBeFalse();
        entries[1].ChangedBy.ShouldBe(email);
        entries[1].UpdatedBy.ShouldBeNull();
        entries[1].Status.ShouldBe(HydrantStatus.Operational);
        entries[1].Street.ShouldBe("Initialstraße 1");

        var encodedTime = Uri.EscapeDataString(afterCreateUtc.ToString("O"));
        var asOfResponse = await client.GetAsync($"/api/hydrants/{created.Id}/history/as-of?pointInTimeUtc={encodedTime}");
        asOfResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var asOfDto = await asOfResponse.Content.ReadFromJsonAsync<HydrantDto>();
        asOfDto.ShouldNotBeNull();
        asOfDto.Status.ShouldBe(HydrantStatus.Operational);
        asOfDto.Street.ShouldBe("Initialstraße 1");
    }

    /// <summary>Prüft, ob ein fehlender oder leerer pointInTimeUtc-Parameter bei GET /api/hydrants/{id}/history/as-of 400 BadRequest liefert.</summary>
    [Fact(DisplayName = "Liefert 400 BadRequest bei fehlendem oder Default-pointInTimeUtc auf TemporalAsOf-Endpunkt")]
    public async Task GetHistoryAsOfWithoutPointInTimeShouldReturnBadRequest()
    {
        var email = $"history-badreq-{Guid.NewGuid():N}@hydrantmanager.local";
        const string password = "HistoryTest123!";

        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Historie",
                LastName = "Tester",
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            (await userManager.CreateAsync(user, password)).Succeeded.ShouldBeTrue();
            (await userManager.AddToRoleAsync(user, SystemRoles.Admin)).Succeeded.ShouldBeTrue();
        }

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginGet = await client.GetAsync("/Account/Login");
        loginGet.EnsureSuccessStatusCode();
        var loginHtml = await loginGet.Content.ReadAsStringAsync();
        var loginTokenMatch = AntiForgeryTokenRegex().Match(loginHtml);
        loginTokenMatch.Success.ShouldBeTrue();

        using var loginContent = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("Email", email),
            new KeyValuePair<string, string>("Password", password),
            new KeyValuePair<string, string>("__RequestVerificationToken", loginTokenMatch.Groups[1].Value)
        ]);
        var loginPost = await client.PostAsync("/Account/Login", loginContent);
        loginPost.StatusCode.ShouldBe(HttpStatusCode.Redirect);

        var hydrantId = Guid.NewGuid();

        var missingResponse = await client.GetAsync($"/api/hydrants/{hydrantId}/history/as-of");
        missingResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var missingProblem = await missingResponse.Content.ReadAsStringAsync();
        missingProblem.ShouldContain("pointInTimeUtc");

        var defaultResponse = await client.GetAsync($"/api/hydrants/{hydrantId}/history/as-of?pointInTimeUtc=0001-01-01T00:00:00Z");
        defaultResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
