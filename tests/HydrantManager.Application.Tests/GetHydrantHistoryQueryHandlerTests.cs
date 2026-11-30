using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Common.Models;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Queries;
using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.ValueObjects;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace HydrantManager.Application.Tests;

public sealed class GetHydrantHistoryQueryHandlerTests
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

    private static Hydrant CreateSnapshotHydrant(
        string number,
        HydrantStatus status,
        string? street,
        string? notes,
        decimal latitude,
        decimal longitude,
        string createdBy,
        DateTimeOffset createdAtUtc,
        string? updatedBy = null,
        DateTimeOffset? updatedAtUtc = null)
    {
        var hydrant = HydrantBuilder.Create()
            .WithNumber(number)
            .OfType(HydrantType.Underground)
            .WithStatus(status)
            .AtLocation(latitude, longitude)
            .WithTechnicalSpecs(100, 1600)
            .WithAddress(street, "Gehweg")
            .WithNotes(notes)
            .CreatedOn(createdAtUtc)
            .Build()
            .Value;

        hydrant.SetCreatedAudit(createdAtUtc, createdBy);
        if (updatedAtUtc.HasValue)
        {
            hydrant.SetUpdatedAudit(updatedAtUtc.Value, updatedBy);
        }

        return hydrant;
    }

    /// <summary>Prüft, ob die Änderungshistorie chronologische Feld-Diffs, Akteure und Neueste-zuerst-Sortierung liefert.</summary>
    [Fact(DisplayName = "Liefert chronologische Feld-Diffs mit Akteuren in absteigender Reihenfolge")]
    public async Task HandleShouldReturnChronologicalFieldDiffsAndActors()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var t0 = new DateTime(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);
        var t1 = new DateTime(2026, 11, 29, 10, 30, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 11, 30, 5, 15, 0, DateTimeKind.Utc);
        var maxUtc = new DateTime(9999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);

        var v0 = CreateSnapshotHydrant(
            "UH-810", HydrantStatus.Operational, "Altstraße 1", "Erstnotiz",
            52.520000m, 13.405000m, "creator-user", t0);
        var v1 = CreateSnapshotHydrant(
            "UH-810", HydrantStatus.MaintenanceRequired, "Neustraße 2", "Erstnotiz",
            52.520000m, 13.405000m, "creator-user", t0, "inspector-1", t1);
        var v2 = CreateSnapshotHydrant(
            "UH-810", HydrantStatus.MaintenanceRequired, "Neustraße 2", "Ventil geprüft",
            52.521000m, 13.405000m, "creator-user", t0, "admin-2", t2);

        var hydrantId = v0.Id;
        db.SeedTemporalHistory(
            hydrantId,
            new TemporalSnapshot<Hydrant>(v0, t0, t1),
            new TemporalSnapshot<Hydrant>(v1, t1, t2),
            new TemporalSnapshot<Hydrant>(v2, t2, maxUtc));

        var result = await mediator.Send(new GetHydrantHistoryQuery(hydrantId));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(3);

        // Neueste Version zuerst
        var latest = result.Value[0];
        latest.ChangeKind.ShouldBe(HydrantHistoryChangeKind.Updated);
        latest.ChangedBy.ShouldBe("admin-2");
        latest.UpdatedBy.ShouldBe("admin-2");
        latest.IsCurrent.ShouldBeTrue();
        latest.ValidFromUtc.ShouldBe(t2);
        latest.ChangedFields.Select(f => f.FieldName).ShouldBe(["Latitude", "Notes"]);
        latest.ChangedFields.Single(f => f.FieldName == "Notes").OldValue.ShouldBe("Erstnotiz");
        latest.ChangedFields.Single(f => f.FieldName == "Notes").NewValue.ShouldBe("Ventil geprüft");

        var middle = result.Value[1];
        middle.ChangeKind.ShouldBe(HydrantHistoryChangeKind.Updated);
        middle.ChangedBy.ShouldBe("inspector-1");
        middle.IsCurrent.ShouldBeFalse();
        middle.ChangedFields.Select(f => f.FieldName).ShouldBe(["Status", "Street"]);
        middle.ChangedFields.Single(f => f.FieldName == "Street").OldValue.ShouldBe("Altstraße 1");
        middle.ChangedFields.Single(f => f.FieldName == "Street").NewValue.ShouldBe("Neustraße 2");

        // Initiale Erstellung fällt auf CreatedBy zurück
        var initial = result.Value[2];
        initial.ChangeKind.ShouldBe(HydrantHistoryChangeKind.Created);
        initial.ChangedBy.ShouldBe("creator-user");
        initial.UpdatedBy.ShouldBeNull();
        initial.IsCurrent.ShouldBeFalse();
        initial.ChangedFields.ShouldBeEmpty();
        initial.ChangesSummary.ShouldContain("Erstellt");
    }

    /// <summary>Prüft, ob bei fehlender Historie Error.NotFound zurückgegeben wird.</summary>
    [Fact(DisplayName = "Gibt NotFound zurück, wenn keine Historie zum Hydranten existiert")]
    public async Task HandleShouldReturnNotFoundWhenHydrantHasNoHistory()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new GetHydrantHistoryQuery(Guid.NewGuid()));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        result.Error.Code.ShouldBe("Hydrant.NotFound");
    }

    /// <summary>Prüft, ob eine leere HydrantId über ValidationBehavior einen Validierungsfehler liefert.</summary>
    [Fact(DisplayName = "Lehnt leere HydrantId über ValidationBehavior mit Validierungsfehler ab")]
    public async Task HandleShouldReturnValidationFailureWhenHydrantIdIsEmpty()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new GetHydrantHistoryQuery(Guid.Empty));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    /// <summary>Prüft, ob GetHydrantAtPointInTimeQuery den passenden historischen Zustand zum UTC-Zeitpunkt liefert.</summary>
    [Fact(DisplayName = "Liefert den exakten Hydranten-Zustand zu einem historischen UTC-Zeitpunkt")]
    public async Task GetHydrantAtPointInTimeShouldReturnMatchingSnapshot()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var t0 = new DateTime(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);
        var t1 = new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
        var maxUtc = new DateTime(9999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);

        var v0 = CreateSnapshotHydrant(
            "UH-811", HydrantStatus.Operational, "Basisstraße", null,
            52.52m, 13.40m, "creator", t0);
        var v1 = CreateSnapshotHydrant(
            "UH-811", HydrantStatus.Defect, "Defektstraße", "Schieber klemmt",
            52.52m, 13.40m, "creator", t0, "updater", t1);

        var hydrantId = v0.Id;
        db.SeedTemporalHistory(
            hydrantId,
            new TemporalSnapshot<Hydrant>(v0, t0, t1),
            new TemporalSnapshot<Hydrant>(v1, t1, maxUtc));

        var atOld = await mediator.Send(
            new GetHydrantAtPointInTimeQuery(hydrantId, new DateTimeOffset(t0.AddMinutes(30), TimeSpan.Zero)));
        var atBoundary = await mediator.Send(
            new GetHydrantAtPointInTimeQuery(hydrantId, new DateTimeOffset(t1, TimeSpan.Zero)));
        var beforeCreation = await mediator.Send(
            new GetHydrantAtPointInTimeQuery(hydrantId, new DateTimeOffset(t0.AddMinutes(-1), TimeSpan.Zero)));

        atOld.IsSuccess.ShouldBeTrue();
        atOld.Value.Status.ShouldBe(HydrantStatus.Operational);
        atOld.Value.Street.ShouldBe("Basisstraße");

        atBoundary.IsSuccess.ShouldBeTrue();
        atBoundary.Value.Status.ShouldBe(HydrantStatus.Defect);
        atBoundary.Value.Street.ShouldBe("Defektstraße");

        beforeCreation.IsFailure.ShouldBeTrue();
        beforeCreation.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    /// <summary>Prüft, ob bei identischem ValidFromUtc deterministisch nach ValidToUtc sortiert wird.</summary>
    [Fact(DisplayName = "Sortiert Versionen mit identischem ValidFromUtc deterministisch über ValidToUtc")]
    public async Task HandleShouldOrderDeterministicallyByValidToWhenValidFromIsIdentical()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var sameTick = new DateTime(2026, 11, 30, 5, 0, 0, DateTimeKind.Utc);
        var maxUtc = new DateTime(9999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);

        var v0 = CreateSnapshotHydrant(
            "UH-812", HydrantStatus.Operational, "Altstraße 1", null,
            52.52m, 13.40m, "creator-1", sameTick);
        var v1 = CreateSnapshotHydrant(
            "UH-812", HydrantStatus.MaintenanceRequired, "Neustraße 2", "Geprüft",
            52.52m, 13.40m, "creator-1", sameTick, "updater-2", sameTick);

        var hydrantId = v0.Id;
        // Aktive Version (ValidTo = 9999) bewusst zuerst einspeisen, um Tie-Breaker zu erzwingen
        db.SeedTemporalHistory(
            hydrantId,
            new TemporalSnapshot<Hydrant>(v1, sameTick, maxUtc),
            new TemporalSnapshot<Hydrant>(v0, sameTick, sameTick));

        var result = await mediator.Send(new GetHydrantHistoryQuery(hydrantId));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);

        result.Value[0].ChangeKind.ShouldBe(HydrantHistoryChangeKind.Updated);
        result.Value[0].IsCurrent.ShouldBeTrue();
        result.Value[0].Street.ShouldBe("Neustraße 2");
        result.Value[0].ChangedFields.Select(f => f.FieldName).ShouldBe(["Status", "Street", "Notes"]);

        result.Value[1].ChangeKind.ShouldBe(HydrantHistoryChangeKind.Created);
        result.Value[1].IsCurrent.ShouldBeFalse();
        result.Value[1].Street.ShouldBe("Altstraße 1");
        result.Value[1].ChangedFields.ShouldBeEmpty();
    }

    /// <summary>Prüft, ob leere oder nur aus Leerzeichen bestehende Akteure sauber auf CreatedBy bzw. system zurückfallen.</summary>
    [Fact(DisplayName = "Behandelt leere und Whitespace-Akteure als abwesend und fällt auf CreatedBy oder system zurück")]
    public async Task HandleShouldFallbackWhitespaceActorsToCreatedByOrSystem()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TestApplicationDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var t0 = new DateTime(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);
        var t1 = new DateTime(2026, 11, 29, 8, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);
        var maxUtc = new DateTime(9999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);

        var v0 = CreateSnapshotHydrant(
            "UH-813", HydrantStatus.Operational, "Straße 1", null,
            52.52m, 13.40m, "   ", t0);
        var v1 = CreateSnapshotHydrant(
            "UH-813", HydrantStatus.MaintenanceRequired, "Straße 2", null,
            52.52m, 13.40m, "creator-fallback", t0, "", t1);
        var v2 = CreateSnapshotHydrant(
            "UH-813", HydrantStatus.Defect, "Straße 3", null,
            52.52m, 13.40m, "\t", t0, "   ", t2);

        var hydrantId = v0.Id;
        db.SeedTemporalHistory(
            hydrantId,
            new TemporalSnapshot<Hydrant>(v0, t0, t1),
            new TemporalSnapshot<Hydrant>(v1, t1, t2),
            new TemporalSnapshot<Hydrant>(v2, t2, maxUtc));

        var result = await mediator.Send(new GetHydrantHistoryQuery(hydrantId));

        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(3);

        result.Value[0].ChangedBy.ShouldBe("system");
        result.Value[1].ChangedBy.ShouldBe("creator-fallback");
        result.Value[2].ChangedBy.ShouldBe("system");
    }

    /// <summary>Prüft, ob ein Standardwert für PointInTimeUtc über ValidationBehavior abgelehnt wird.</summary>
    [Fact(DisplayName = "Lehnt default(DateTimeOffset) bei GetHydrantAtPointInTimeQuery mit Validierungsfehler ab")]
    public async Task GetHydrantAtPointInTimeShouldReturnValidationFailureWhenPointInTimeIsDefault()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new GetHydrantAtPointInTimeQuery(Guid.NewGuid(), default));

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }
}
