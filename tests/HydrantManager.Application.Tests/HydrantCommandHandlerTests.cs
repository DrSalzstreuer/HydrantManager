using System.Reflection;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Commands;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace HydrantManager.Application.Tests;

public sealed class HydrantCommandHandlerTests
{
    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<TestApplicationDbContext>(o =>
            o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<TestApplicationDbContext>());
        services.AddSingleton<ICurrentUserService, TestCurrentUserService>();
        services.AddSingleton<IDateTimeProvider, TestDateTimeProvider>();
        services.AddSingleton<IConcurrencyNotificationService, NoOpConcurrencyNotificationService>();
        services.AddApplication();
        return services.BuildServiceProvider();
    }

    private static void SetRowVersion(Hydrant hydrant, byte[] rowVersion)
    {
        typeof(AggregateRoot)
            .GetProperty(nameof(AggregateRoot.RowVersion), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(hydrant, rowVersion);
    }

    /// <summary>Prüft, ob CreateHydrantCommand einen neuen Hydranten speichert und Duplikate ablehnt.</summary>
    [Fact(DisplayName = "Speichert neuen Hydranten und lehnt doppelte Hydrantennummern ab")]
    public async Task CreateHydrant_Should_Persist_And_Reject_Duplicates()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var command = new CreateHydrantCommand(
            "UH-500",
            HydrantType.Underground,
            HydrantStatus.Operational,
            52.52m,
            13.40m,
            100,
            1600,
            "Teststraße 1",
            "Gehweg",
            "Notiz");

        var first = await mediator.Send(command);
        first.IsSuccess.ShouldBeTrue();
        first.Value.Number.ShouldBe("UH-500");

        var duplicate = await mediator.Send(command);
        duplicate.IsFailure.ShouldBeTrue();
        duplicate.Error.Type.ShouldBe(ErrorType.Conflict);
        duplicate.Error.Code.ShouldBe("Hydrant.DuplicateNumber");
    }

    /// <summary>Prüft automatischen 3-Wege-Merge bei nicht-überlappenden Feldänderungen trotz älterer RowVersion.</summary>
    [Fact(DisplayName = "Führt getrennte Feldänderungen automatisch per 3-Wege-Merge zusammen")]
    public async Task UpdateHydrant_Should_AutoMerge_NonConflicting_Field_Changes()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<TestApplicationDbContext>();

        var created = (await mediator.Send(new CreateHydrantCommand(
            "UH-600",
            HydrantType.Underground,
            HydrantStatus.Operational,
            52.52m,
            13.40m,
            100,
            1600,
            "Basisstraße 1",
            "Nord",
            "Alt"))).Value;

        var entity = await db.Hydrants.SingleAsync(h => h.Id == created.Id);
        // Simulate another user already updated Notes in DB and advanced RowVersion to v2
        entity.UpdateDetails(
            entity.Number,
            entity.Type,
            entity.Status,
            entity.Location,
            entity.NominalDiameterMm,
            entity.FlowRateLitersPerMin,
            entity.Street,
            entity.LocationHint,
            "DB-Notiz von User A");
        SetRowVersion(entity, [0, 0, 0, 2]);
        await db.SaveChangesAsync();

        var baseSnapshot = new HydrantBaseSnapshot(
            "UH-600", HydrantType.Underground, HydrantStatus.Operational,
            52.52m, 13.40m, 100, 1600, "Basisstraße 1", "Nord", "Alt");

        // User B changes only Street while holding stale RowVersion v1
        var updateResult = await mediator.Send(new UpdateHydrantCommand(
            created.Id,
            "UH-600",
            HydrantType.Underground,
            HydrantStatus.Operational,
            52.52m,
            13.40m,
            100,
            1600,
            "Neue Straße von User B",
            "Nord",
            "Alt",
            Convert.ToBase64String([0, 0, 0, 1]),
            baseSnapshot));

        updateResult.IsSuccess.ShouldBeTrue();
        updateResult.Value.Street.ShouldBe("Neue Straße von User B");
        updateResult.Value.Notes.ShouldBe("DB-Notiz von User A");
    }

    /// <summary>Prüft, ob derselbe geänderte Wert zu einem echten ConcurrencyConflict mit Details führt.</summary>
    [Fact(DisplayName = "Meldet ConcurrencyConflict, wenn zwei Benutzer dasselbe Feld unterschiedlich ändern")]
    public async Task UpdateHydrant_Should_Return_ConcurrencyConflict_When_Same_Field_Changed()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<TestApplicationDbContext>();

        var created = (await mediator.Send(new CreateHydrantCommand(
            "UH-700",
            HydrantType.Underground,
            HydrantStatus.Operational,
            52.52m,
            13.40m,
            100,
            1600,
            "Basisstraße 1",
            "Nord",
            "Alt"))).Value;

        var entity = await db.Hydrants.SingleAsync(h => h.Id == created.Id);
        entity.UpdateDetails(
            entity.Number,
            entity.Type,
            HydrantStatus.Defect,
            entity.Location,
            entity.NominalDiameterMm,
            entity.FlowRateLitersPerMin,
            entity.Street,
            entity.LocationHint,
            entity.Notes);
        SetRowVersion(entity, [0, 0, 0, 2]);
        await db.SaveChangesAsync();

        var baseSnapshot = new HydrantBaseSnapshot(
            "UH-700", HydrantType.Underground, HydrantStatus.Operational,
            52.52m, 13.40m, 100, 1600, "Basisstraße 1", "Nord", "Alt");

        // User B also changes Status to MaintenanceRequired while holding stale v1
        var conflictResult = await mediator.Send(new UpdateHydrantCommand(
            created.Id,
            "UH-700",
            HydrantType.Underground,
            HydrantStatus.MaintenanceRequired,
            52.52m,
            13.40m,
            100,
            1600,
            "Basisstraße 1",
            "Nord",
            "Alt",
            Convert.ToBase64String([0, 0, 0, 1]),
            baseSnapshot));

        conflictResult.IsFailure.ShouldBeTrue();
        conflictResult.Error.Type.ShouldBe(ErrorType.ConcurrencyConflict);
        conflictResult.Error.ConcurrencyDetails.ShouldNotBeNull();
        conflictResult.Error.ConcurrencyDetails.CurrentRowVersionBase64.ShouldBe(Convert.ToBase64String([0, 0, 0, 2]));
        conflictResult.Error.ConcurrencyDetails.Conflicts.ShouldContain(c => c.FieldName == nameof(UpdateHydrantCommand.Status));
    }
}
