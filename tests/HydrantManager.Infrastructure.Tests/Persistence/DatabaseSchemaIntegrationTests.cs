using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Enums;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Infrastructure.Persistence;
using HydrantManager.Infrastructure.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace HydrantManager.Infrastructure.Tests.Persistence;

[Collection(SqlServerTestCollection.CollectionName)]
public sealed class DatabaseSchemaIntegrationTests(SqlServerTestDatabaseFixture fixture)
{
    /// <summary>Prüft, ob beide DbContexte ihre Tabellen und __EFMigrationsHistory in den vorgesehenen SQL-Schemas anlegen.</summary>
    [Fact(DisplayName = "Legt Identity- und Fach-Tabellen in getrennten SQL-Schemas an")]
    public async Task Migrations_Should_Create_Expected_Sql_Schemas_And_Tables()
    {
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.name + '.' + t.name
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            """;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        tables.ShouldContain("identity.__EFMigrationsHistory");
        tables.ShouldContain("identity.AspNetUsers");
        tables.ShouldContain("identity.AspNetUserPasskeys");
        tables.ShouldContain("hydrants.__EFMigrationsHistory");
        tables.ShouldContain("hydrants.Hydrants");
        tables.ShouldContain("maintenance.MaintenanceRoutes");
        tables.ShouldContain("inspections.InspectionReports");
    }

    /// <summary>Prüft, ob SQL Server RowVersion bei gleichzeitiger Änderung eine DbUpdateConcurrencyException auslöst.</summary>
    [Fact(DisplayName = "Erzwingt SQL-Server-RowVersion-Optimistic-Concurrency bei paralleler Bearbeitung")]
    public async Task RowVersion_Should_Detect_Concurrent_Update_On_SqlServer()
    {
        var hydrant = HydrantBuilder.Create()
            .WithNumber($"UH-{Guid.NewGuid():N}"[..12])
            .OfType(HydrantType.Underground)
            .WithStatus(HydrantStatus.Operational)
            .AtLocation(52.520008m, 13.404954m)
            .WithAddress("Testweg 1")
            .CreatedOn(DateTimeOffset.UtcNow)
            .Build()
            .Value;

        await using (var setupContext = fixture.CreateHydrantDbContext("setup-user"))
        {
            setupContext.Hydrants.Add(hydrant);
            await setupContext.SaveChangesAsync();
        }

        try
        {
            await using var contextA = fixture.CreateHydrantDbContext("user-a");
            await using var contextB = fixture.CreateHydrantDbContext("user-b");

            var entityA = await contextA.Hydrants.SingleAsync(h => h.Id == hydrant.Id);
            var entityB = await contextB.Hydrants.SingleAsync(h => h.Id == hydrant.Id);

            entityA.UpdateDetails(
                entityA.Number,
                entityA.Type,
                HydrantStatus.MaintenanceRequired,
                entityA.Location,
                entityA.NominalDiameterMm,
                entityA.FlowRateLitersPerMin,
                "Geaendert durch A",
                entityA.LocationHint,
                entityA.Notes);
            await contextA.SaveChangesAsync();

            entityB.UpdateDetails(
                entityB.Number,
                entityB.Type,
                HydrantStatus.Defect,
                entityB.Location,
                entityB.NominalDiameterMm,
                entityB.FlowRateLitersPerMin,
                "Geaendert durch B",
                entityB.LocationHint,
                entityB.Notes);

            await Should.ThrowAsync<DbUpdateConcurrencyException>(() => contextB.SaveChangesAsync());
        }
        finally
        {
            await using var cleanupContext = fixture.CreateHydrantDbContext("cleanup-user");
            await cleanupContext.Hydrants.Where(h => h.Id == hydrant.Id).ExecuteDeleteAsync();
        }
    }

    /// <summary>Prüft, ob IdentitySeeder Rollen, Demo-Benutzer und Hydranten idempotent anlegt.</summary>
    [Fact(DisplayName = "Führt IdentitySeeder idempotent auf der isolierten Test-Datenbank aus")]
    public async Task IdentitySeeder_Should_Seed_Roles_Users_And_Hydrants_Idempotently()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.UserName.Returns("seeder-test");
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero));
        dateTimeProvider.TodayUtc.Returns(new DateOnly(2026, 11, 29));

        services.AddSingleton(currentUser);
        services.AddSingleton(dateTimeProvider);

        services.AddDbContext<HydrantDbContext>(options =>
            options.UseSqlServer(fixture.ConnectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Hydrants)));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<HydrantDbContext>());

        services.AddDbContext<IdentityAppDbContext>(options =>
            options.UseSqlServer(fixture.ConnectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Identity)));

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
        })
        .AddEntityFrameworkStores<IdentityAppDbContext>()
        .AddDefaultTokenProviders();

        await using var provider = services.BuildServiceProvider();

        await IdentitySeeder.SeedAsync(provider, seedDemoData: true);
        await IdentitySeeder.SeedAsync(provider, seedDemoData: true);

        await using var verifyHydrants = fixture.CreateHydrantDbContext();
        (await verifyHydrants.Hydrants.CountAsync()).ShouldBeGreaterThanOrEqualTo(4);

        await using var verifyIdentity = fixture.CreateIdentityDbContext();
        (await verifyIdentity.Users.AnyAsync(u => u.Email == "admin@hydrantmanager.local")).ShouldBeTrue();
    }
}
