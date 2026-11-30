using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.ValueObjects;
using HydrantManager.Infrastructure.Tests.Fixtures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace HydrantManager.Infrastructure.Tests.Persistence;

[Collection(SqlServerTestCollection.CollectionName)]
public sealed class TemporalTablesIntegrationTests(SqlServerTestDatabaseFixture fixture)
{
    private static readonly (string Schema, string Table)[] _expectedTemporalTables =
    [
        ("hydrants", "Hydrants"),
        ("maintenance", "ChecklistTemplates"),
        ("maintenance", "ChecklistTemplateItems"),
        ("maintenance", "MaintenancePlans"),
        ("maintenance", "MaintenanceRoutes"),
        ("maintenance", "RouteAssignments"),
        ("maintenance", "RouteStops"),
        ("inspections", "InspectionReports"),
        ("inspections", "InspectionAnswers"),
        ("inspections", "InspectionPhotos")
    ];

    /// <summary>Prüft, ob alle 10 operativen Tabellen in Yggdrasil als System-Versioned Temporal Tables mit History-Tabellen im Schema history konfiguriert sind.</summary>
    [Fact(DisplayName = "Aktiviert System-Versioned Temporal Tables und history-Tabellen für alle 10 Yggdrasil-Entitäten")]
    public async Task AllTenDomainTablesShouldBeSystemVersionedWithHistorySchema()
    {
        await using var connection = new SqlConnection(fixture.YggdrasilConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                s.name AS TableSchema,
                t.name AS TableName,
                t.temporal_type AS TemporalType,
                hs.name AS HistorySchema,
                ht.name AS HistoryTable
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            LEFT JOIN sys.tables ht ON t.history_table_id = ht.object_id
            LEFT JOIN sys.schemas hs ON ht.schema_id = hs.schema_id
            WHERE t.temporal_type = 2
            """;

        var temporalMap = new Dictionary<string, (string HistorySchema, string HistoryTable)>(StringComparer.OrdinalIgnoreCase);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var key = $"{reader.GetString(0)}.{reader.GetString(1)}";
            temporalMap[key] = (reader.GetString(3), reader.GetString(4));
        }

        temporalMap.Count.ShouldBe(10);
        foreach (var (schema, table) in _expectedTemporalTables)
        {
            var key = $"{schema}.{table}";
            temporalMap.ShouldContainKey(key);
            temporalMap[key].HistorySchema.ShouldBe("history");
            temporalMap[key].HistoryTable.ShouldBe(table);
        }
    }

    /// <summary>Prüft Erstellen, Aktualisieren inkl. ComplexProperty Location, TemporalAll, TemporalAsOf und Löschen auf echtem SQL Server.</summary>
    [Fact(DisplayName = "Protokolliert Erstellen, Ändern inkl. GeoLocation, TemporalAsOf und Löschen eines Hydranten in Yggdrasil.history")]
    public async Task HydrantLifecycleShouldPopulateTemporalHistoryAndSupportPointInTimeQueries()
    {
        var hydrant = HydrantBuilder.Create()
            .WithNumber($"UH-{Guid.NewGuid():N}"[..12])
            .OfType(HydrantType.Pillar)
            .WithStatus(HydrantStatus.Operational)
            .AtLocation(52.520008m, 13.404954m)
            .WithTechnicalSpecs(100, 1600)
            .WithAddress("Florianstraße 1", "Vorplatz")
            .WithNotes("Initial")
            .CreatedOn(DateTimeOffset.UtcNow)
            .Build()
            .Value;

        await using (var createContext = fixture.CreateYggdrasilDbContext("user-alpha"))
        {
            createContext.Hydrants.Add(hydrant);
            await createContext.SaveChangesAsync();
        }

        await Task.Delay(50);
        var afterCreateUtc = DateTime.UtcNow;
        await Task.Delay(50);

        await using (var updateContext = fixture.CreateYggdrasilDbContext("user-beta"))
        {
            var loaded = await updateContext.Hydrants.SingleAsync(h => h.Id == hydrant.Id);
            loaded.UpdateDetails(
                loaded.Number,
                loaded.Type,
                HydrantStatus.MaintenanceRequired,
                GeoLocation.Create(52.525000m, 13.410000m).Value,
                loaded.NominalDiameterMm,
                loaded.FlowRateLitersPerMin,
                "Florianstraße 9",
                loaded.LocationHint,
                "Wartung geplant");
            await updateContext.SaveChangesAsync();
        }

        await Task.Delay(50);

        await using (var locationOnlyContext = fixture.CreateYggdrasilDbContext("user-gamma"))
        {
            var loaded = await locationOnlyContext.Hydrants.SingleAsync(h => h.Id == hydrant.Id);
            loaded.UpdateDetails(
                loaded.Number,
                loaded.Type,
                loaded.Status,
                GeoLocation.Create(52.530000m, 13.415000m).Value,
                loaded.NominalDiameterMm,
                loaded.FlowRateLitersPerMin,
                loaded.Street,
                loaded.LocationHint,
                loaded.Notes);
            await locationOnlyContext.SaveChangesAsync();
        }

        await using (var queryContext = fixture.CreateYggdrasilDbContext("reader"))
        {
            var history = await queryContext.GetTemporalHistoryAsync<Hydrant>(hydrant.Id);
            history.Count.ShouldBe(3);

            history[0].Entity.UpdatedBy.ShouldBe("user-gamma");
            history[0].Entity.Location.Latitude.ShouldBe(52.530000m);
            history[0].ValidToUtc.Year.ShouldBe(9999);

            history[1].Entity.UpdatedBy.ShouldBe("user-beta");
            history[1].Entity.Status.ShouldBe(HydrantStatus.MaintenanceRequired);
            history[1].Entity.Street.ShouldBe("Florianstraße 9");
            history[1].Entity.Location.Latitude.ShouldBe(52.525000m);
            history[1].ValidToUtc.Year.ShouldNotBe(9999);

            history[2].Entity.CreatedBy.ShouldBe("user-alpha");
            history[2].Entity.UpdatedBy.ShouldBeNull();
            history[2].Entity.Status.ShouldBe(HydrantStatus.Operational);
            history[2].Entity.Location.Latitude.ShouldBe(52.520008m);

            var asOfCreate = await queryContext.GetTemporalAsOfAsync<Hydrant>(hydrant.Id, afterCreateUtc);
            asOfCreate.ShouldNotBeNull();
            asOfCreate.Status.ShouldBe(HydrantStatus.Operational);
            asOfCreate.Street.ShouldBe("Florianstraße 1");
            asOfCreate.Location.Latitude.ShouldBe(52.520008m);
        }

        // Hartes Löschen muss alle bisherigen Snapshots in history.* erhalten
        await using (var deleteContext = fixture.CreateYggdrasilDbContext("deleter"))
        {
            var toDelete = await deleteContext.Hydrants.SingleAsync(h => h.Id == hydrant.Id);
            deleteContext.Hydrants.Remove(toDelete);
            await deleteContext.SaveChangesAsync();
        }

        await using (var afterDeleteContext = fixture.CreateYggdrasilDbContext("reader"))
        {
            (await afterDeleteContext.Hydrants.AnyAsync(h => h.Id == hydrant.Id)).ShouldBeFalse();
            var archivedHistory = await afterDeleteContext.GetTemporalHistoryAsync<Hydrant>(hydrant.Id);
            archivedHistory.Count.ShouldBe(3);
            archivedHistory.ShouldAllBe(snapshot => snapshot.ValidToUtc.Year < 9999);
        }
    }

    /// <summary>Prüft, ob DeleteBehavior.Cascade beim Löschen einer Checklisten-Vorlage Kind-Datensätze sauber in history.* archiviert.</summary>
    [Fact(DisplayName = "Archiviert Kind-Datensätze bei DeleteBehavior.Cascade sauber in history-Tabellen")]
    public async Task CascadeDeleteShouldArchiveChildRowsInHistoryTable()
    {
        var template = ChecklistTemplate.Create("Temporal-Testvorlage", "Für Cascade-Test", 1, true).Value;
        var item = template.AddItem("Druckprüfung", ChecklistItemType.Numeric, true, 1, "Bar", "4-10").Value;

        await using (var createContext = fixture.CreateYggdrasilDbContext("template-creator"))
        {
            createContext.ChecklistTemplates.Add(template);
            await createContext.SaveChangesAsync();
        }

        await using (var deleteContext = fixture.CreateYggdrasilDbContext("template-deleter"))
        {
            var loaded = await deleteContext.ChecklistTemplates
                .Include(t => t.Items)
                .SingleAsync(t => t.Id == template.Id);
            deleteContext.ChecklistTemplates.Remove(loaded);
            await deleteContext.SaveChangesAsync();
        }

        await using var verifyContext = fixture.CreateYggdrasilDbContext("reader");
        var templateHistory = await verifyContext.GetTemporalHistoryAsync<ChecklistTemplate>(template.Id);
        var itemHistory = await verifyContext.GetTemporalHistoryAsync<ChecklistTemplateItem>(item.Id);

        templateHistory.Count.ShouldBe(1);
        templateHistory[0].ValidToUtc.Year.ShouldBeLessThan(9999);
        itemHistory.Count.ShouldBe(1);
        itemHistory[0].Entity.Title.ShouldBe("Druckprüfung");
        itemHistory[0].ValidToUtc.Year.ShouldBeLessThan(9999);
    }
}
