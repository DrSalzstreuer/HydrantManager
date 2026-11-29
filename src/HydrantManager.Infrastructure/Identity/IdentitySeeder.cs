using System.Security.Claims;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Common.Security;
using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using HydrantManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HydrantManager.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        bool seedDemoData,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var dbContext = services.GetRequiredService<YggdrasilDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var dateTimeProvider = services.GetRequiredService<IDateTimeProvider>();

        await SeedRolesAndPermissionsAsync(roleManager);

        if (seedDemoData)
        {
            var adminUser = await EnsureUserAsync(
                userManager,
                "admin@hydrantmanager.local",
                "Admin123!",
                "System",
                "Administrator",
                SystemRoles.Admin,
                dateTimeProvider.UtcNow);

            var inspectorUser = await EnsureUserAsync(
                userManager,
                "dienst1@hydrantmanager.local",
                "Dienst123!",
                "Max",
                "Mustermann",
                SystemRoles.Inspector,
                dateTimeProvider.UtcNow);

            await SeedSampleDomainDataAsync(
                dbContext,
                adminUser.Id,
                inspectorUser.Id,
                dateTimeProvider.UtcNow,
                cancellationToken);
        }
    }

    private static async Task SeedRolesAndPermissionsAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var roleName in SystemRoles.All)
        {
            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                role = new ApplicationRole(roleName, $"System role: {roleName}");
                await roleManager.CreateAsync(role);
            }

            if (!Permissions.RoleDefaultPermissions.TryGetValue(roleName, out var expectedPermissions))
            {
                continue;
            }

            var existingClaims = await roleManager.GetClaimsAsync(role);
            var existingPermissionValues = existingClaims
                .Where(c => c.Type == Permissions.ClaimType)
                .Select(c => c.Value)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var permission in expectedPermissions)
            {
                if (!existingPermissionValues.Contains(permission))
                {
                    await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission));
                }
            }
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string firstName,
        string lastName,
        string role,
        DateTimeOffset nowUtc)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                IsActive = true,
                CreatedAtUtc = nowUtc
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed user '{email}': {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedSampleDomainDataAsync(
        YggdrasilDbContext dbContext,
        Guid adminUserId,
        Guid inspectorUserId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Hydrants.AnyAsync(cancellationToken))
        {
            return;
        }

        var checklist = ChecklistTemplateBuilder.Create()
            .WithName("DIN / Hydrantendienst Standard-Prüfprotokoll")
            .WithDescription("Standardisierte Checkliste für Unterflur-, Überflurhydranten und Saugstellen.")
            .WithVersion(1)
            .AddItem("Hinweisschild vorhanden und lesbar", ChecklistItemType.TriState, true)
            .AddItem("Straßenkappe / Schacht frei zugänglich und unbeschädigt", ChecklistItemType.TriState, true)
            .AddItem("Bedienungs-Spindel leichtgängig", ChecklistItemType.TriState, true)
            .AddItem("Klauen / Kupplungen und Dichtungen intakt", ChecklistItemType.TriState, true)
            .AddItem("Hydrant gespült und Entwässerung geprüft", ChecklistItemType.Boolean, true)
            .AddItem("Statischer / dynamischer Fließdruck (bar)", ChecklistItemType.Numeric, false, expectedRangeHint: "2.0 - 8.0 bar")
            .AddItem("Zusätzliche Mängel / Bemerkungen", ChecklistItemType.Text, false)
            .Build()
            .Value;

        dbContext.ChecklistTemplates.Add(checklist);

        var today = DateOnly.FromDateTime(nowUtc.UtcDateTime);
        var plan = MaintenancePlan.Create(
            $"Jahreswartung {today.Year} – Bezirk Mitte",
            today.Year,
            checklist.Id,
            new DateOnly(today.Year, 1, 1),
            new DateOnly(today.Year, 12, 31),
            "Regulärer Hydrantendienst gemäß Wartungsplan.")
            .Value;

        dbContext.MaintenancePlans.Add(plan);

        Hydrant[] hydrants =
        [
            HydrantBuilder.Create()
                .WithNumber("UH-101")
                .OfType(HydrantType.Underground)
                .WithStatus(HydrantStatus.Operational)
                .AtLocation(52.520008m, 13.404954m)
                .WithTechnicalSpecs(100, 1600)
                .WithAddress("Alexanderplatz 1", "Vor dem Haupteingang, Gehweg Nord")
                .WithNotes("Regelprüfung ohne Befund.")
                .CreatedOn(nowUtc)
                .Build().Value,

            HydrantBuilder.Create()
                .WithNumber("OH-102")
                .OfType(HydrantType.Pillar)
                .WithStatus(HydrantStatus.MaintenanceRequired)
                .AtLocation(52.521840m, 13.413215m)
                .WithTechnicalSpecs(100, 1800)
                .WithAddress("Karl-Liebknecht-Str. 29", "Grünstreifen Ecke Kleine Alexanderstraße")
                .WithNotes("Schutzkappe schwergängig, bei nächster Tour schmieren.")
                .CreatedOn(nowUtc)
                .Build().Value,

            HydrantBuilder.Create()
                .WithNumber("UH-103")
                .OfType(HydrantType.Underground)
                .WithStatus(HydrantStatus.Operational)
                .AtLocation(52.517037m, 13.388860m)
                .WithTechnicalSpecs(80, 1200)
                .WithAddress("Unter den Linden 42", "Fahrbahnrand Südseite")
                .CreatedOn(nowUtc)
                .Build().Value,

            HydrantBuilder.Create()
                .WithNumber("OH-104")
                .OfType(HydrantType.Pillar)
                .WithStatus(HydrantStatus.Defect)
                .AtLocation(52.514521m, 13.397792m)
                .WithTechnicalSpecs(100, 1500)
                .WithAddress("Gendarmenmarkt 5", "Westseite Konzerthaus")
                .WithNotes("Spindeldichtung leicht undicht – Reparatur beauftragt.")
                .CreatedOn(nowUtc)
                .Build().Value,

            HydrantBuilder.Create()
                .WithNumber("SS-105")
                .OfType(HydrantType.SuctionPoint)
                .WithStatus(HydrantStatus.Operational)
                .AtLocation(52.522910m, 13.399120m)
                .WithTechnicalSpecs(150, 2400)
                .WithAddress("Monbijoubrücke 2", "Uferzugang Spree")
                .WithNotes("Saugstelle für Großschadenslagen.")
                .CreatedOn(nowUtc)
                .Build().Value
        ];

        dbContext.Hydrants.AddRange(hydrants);

        var route = MaintenanceRouteBuilder.Create()
            .ForPlan(plan.Id)
            .WithName("Tagestour Mitte – Gruppe A")
            .ScheduledFor(today)
            .WithNotes("Priorisierte Kontrolle inklusive Überflurhydrant Karl-Liebknecht-Str.")
            .AssignUsers(adminUserId, inspectorUserId)
            .WithStops(hydrants[0].Id, hydrants[1].Id, hydrants[3].Id)
            .Build(nowUtc)
            .Value;

        dbContext.MaintenanceRoutes.Add(route);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
