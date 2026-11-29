using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Enums;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Infrastructure.Persistence;
using HydrantManager.Infrastructure.Persistence.Hugin;
using HydrantManager.Infrastructure.Persistence.Munin;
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
    /// <summary>Prüft, ob alle 4 nordischen Datenbanken ihre Tabellen und __EFMigrationsHistory in getrennten Schemas anlegen.</summary>
    [Fact(DisplayName = "Erstellt alle 4 nordischen Datenbanken (Heimdall, Yggdrasil, Munin, Hugin) mit getrennten SQL-Schemas")]
    public async Task Migrations_Should_Create_All_Four_Nordic_Databases_And_Schemas()
    {
        var heimdallTables = await GetTablesAsync(fixture.HeimdallConnectionString);
        heimdallTables.ShouldContain("identity.__EFMigrationsHistory");
        heimdallTables.ShouldContain("identity.AspNetUsers");
        heimdallTables.ShouldContain("identity.AspNetUserPasskeys");
        heimdallTables.ShouldNotContain("hydrants.Hydrants");

        var yggdrasilTables = await GetTablesAsync(fixture.YggdrasilConnectionString);
        yggdrasilTables.ShouldContain("hydrants.__EFMigrationsHistory");
        yggdrasilTables.ShouldContain("hydrants.Hydrants");
        yggdrasilTables.ShouldContain("maintenance.MaintenanceRoutes");
        yggdrasilTables.ShouldContain("inspections.InspectionReports");
        yggdrasilTables.ShouldNotContain("identity.AspNetUsers");
        yggdrasilTables.ShouldNotContain("audit.AuditLogEntries");

        var muninTables = await GetTablesAsync(fixture.MuninConnectionString);
        muninTables.ShouldContain("audit.__EFMigrationsHistory");
        muninTables.ShouldContain("audit.AuditLogEntries");

        var huginTables = await GetTablesAsync(fixture.HuginConnectionString);
        huginTables.ShouldContain("jobs.__EFMigrationsHistory");
        huginTables.ShouldContain("mail.EmailOutboxMessages");
    }

    /// <summary>Prüft, ob MuninDbContext und HuginDbContext unabhängig voneinander persistieren können.</summary>
    [Fact(DisplayName = "Persistiert Audit-Einträge in Munin und E-Mail-Outbox in Hugin unabhängig voneinander")]
    public async Task Munin_And_Hugin_Should_Persist_Independently()
    {
        var traceId = Guid.NewGuid().ToString("N");
        var auditEntry = new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            OccurredAtUtc = DateTimeOffset.UtcNow,
            ActorUserName = "test-inspector",
            EntityType = "Hydrant",
            EntityId = Guid.NewGuid().ToString(),
            Action = "Updated",
            ChangedFieldsJson = "{\"Status\":\"Operational\"}",
            TraceId = traceId
        };

        var mailEntry = new EmailOutboxMessage
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            RecipientEmail = "feuerwehr@example.local",
            Subject = "Testbenachrichtigung",
            BodyHtml = "<p>Hallo</p>",
            Status = "Pending"
        };

        await using (var munin = fixture.CreateMuninDbContext())
        {
            munin.AuditLogEntries.Add(auditEntry);
            await munin.SaveChangesAsync();
        }

        await using (var hugin = fixture.CreateHuginDbContext())
        {
            hugin.EmailOutboxMessages.Add(mailEntry);
            await hugin.SaveChangesAsync();
        }

        await using var verifyMunin = fixture.CreateMuninDbContext();
        (await verifyMunin.AuditLogEntries.AnyAsync(a => a.Id == auditEntry.Id && a.TraceId == traceId)).ShouldBeTrue();

        await using var verifyHugin = fixture.CreateHuginDbContext();
        (await verifyHugin.EmailOutboxMessages.AnyAsync(m => m.Id == mailEntry.Id)).ShouldBeTrue();
    }

    /// <summary>Prüft, ob SQL Server RowVersion in Yggdrasil bei gleichzeitiger Änderung eine DbUpdateConcurrencyException auslöst.</summary>
    [Fact(DisplayName = "Erzwingt SQL-Server-RowVersion-Optimistic-Concurrency in Yggdrasil")]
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

        await using (var setupContext = fixture.CreateYggdrasilDbContext("setup-user"))
        {
            setupContext.Hydrants.Add(hydrant);
            await setupContext.SaveChangesAsync();
        }

        try
        {
            await using var contextA = fixture.CreateYggdrasilDbContext("user-a");
            await using var contextB = fixture.CreateYggdrasilDbContext("user-b");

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
            await using var cleanupContext = fixture.CreateYggdrasilDbContext("cleanup-user");
            await cleanupContext.Hydrants.Where(h => h.Id == hydrant.Id).ExecuteDeleteAsync();
        }
    }

    /// <summary>Prüft, ob IdentitySeeder Rollen in Heimdall und Demo-Hydranten in Yggdrasil idempotent anlegt.</summary>
    [Fact(DisplayName = "Führt IdentitySeeder idempotent über Heimdall und Yggdrasil aus")]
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

        services.AddDbContext<YggdrasilDbContext>(options =>
            options.UseSqlServer(fixture.YggdrasilConnectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Hydrants)));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<YggdrasilDbContext>());

        services.AddDbContext<HeimdallDbContext>(options =>
            options.UseSqlServer(fixture.HeimdallConnectionString, sql =>
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Identity)));

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
        })
        .AddEntityFrameworkStores<HeimdallDbContext>()
        .AddDefaultTokenProviders();

        await using var provider = services.BuildServiceProvider();

        await IdentitySeeder.SeedAsync(provider, seedDemoData: true);
        await IdentitySeeder.SeedAsync(provider, seedDemoData: true);

        await using var verifyYggdrasil = fixture.CreateYggdrasilDbContext();
        (await verifyYggdrasil.Hydrants.CountAsync()).ShouldBeGreaterThanOrEqualTo(4);

        await using var verifyHeimdall = fixture.CreateHeimdallDbContext();
        (await verifyHeimdall.Users.AnyAsync(u => u.Email == "admin@hydrantmanager.local")).ShouldBeTrue();
    }

    private static async Task<HashSet<string>> GetTablesAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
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

        return tables;
    }
}
