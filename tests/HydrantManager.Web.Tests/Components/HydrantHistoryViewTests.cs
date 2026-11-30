using Bunit;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Queries;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using HydrantManager.Web.Components.Features.Hydrants;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Telerik.Blazor.Components;
using Xunit;

namespace HydrantManager.Web.Tests.Components;

public sealed class HydrantHistoryViewTests : BunitContext
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();

    public HydrantHistoryViewTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddTelerikBlazor();
        Services.AddSingleton(_mediator);
    }

    /// <summary>Prüft, ob bei fehlender Historie ein Hinweis im UI erscheint und keine Zeilen gerendert werden.</summary>
    [Fact(DisplayName = "Zeigt einen Warnhinweis an, wenn keine Hydranten-Historie gefunden wurde")]
    public void ShouldRenderAlertWhenHistoryIsNotFound()
    {
        var hydrantId = Guid.NewGuid();
#pragma warning disable CA2012 // NSubstitute-Setup auf ValueTask-Rückgabewert von IMediator.Send
        _mediator.Send(Arg.Is<GetHydrantHistoryQuery>(q => q.HydrantId == hydrantId), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Result.Failure<IReadOnlyList<HydrantHistoryEntryDto>>(
                Error.NotFound("Hydrant.NotFound", $"Hydrant '{hydrantId}' was not found."))));
#pragma warning restore CA2012

        var cut = Render<TelerikRootComponent>(parameters => parameters
            .AddChildContent<HydrantHistoryView>(child => child
                .Add(p => p.HydrantId, hydrantId)));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("hm-alert--warn");
            cut.Markup.ShouldContain(hydrantId.ToString());
        });
    }

    /// <summary>Prüft, ob das TelerikGrid alle Historien-Einträge inkl. Akteur, Zeitstempel, Aktuell-Badge und Feldänderungen anzeigt.</summary>
    [Fact(DisplayName = "Rendert TelerikGrid mit Akteur, Gültigkeitszeitraum, Aktuell-Badge und Änderungszusammenfassung")]
    public void ShouldRenderHistoryGridWithActorsTimestampsAndChanges()
    {
        var hydrantId = Guid.NewGuid();
        var t0 = new DateTime(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
        var t1 = new DateTime(2026, 11, 30, 5, 15, 0, DateTimeKind.Utc);
        var maxUtc = new DateTime(9999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);

        IReadOnlyList<HydrantHistoryEntryDto> entries =
        [
            new(
                hydrantId,
                "UH-900",
                HydrantType.Underground,
                HydrantStatus.MaintenanceRequired,
                52.520000m,
                13.405000m,
                100,
                1600,
                "Neue Straße 5",
                "Gehweg",
                "Wartung nötig",
                null,
                "creator-alpha",
                "inspector-beta",
                "inspector-beta",
                HydrantHistoryChangeKind.Updated,
                t1,
                maxUtc,
                true,
                [new HydrantFieldChangeDto("Status", "Operational", "MaintenanceRequired")],
                "Status: Operational → MaintenanceRequired"),
            new(
                hydrantId,
                "UH-900",
                HydrantType.Underground,
                HydrantStatus.Operational,
                52.520000m,
                13.405000m,
                100,
                1600,
                "Alte Straße 1",
                "Gehweg",
                null,
                null,
                "creator-alpha",
                null,
                "creator-alpha",
                HydrantHistoryChangeKind.Created,
                t0,
                t1,
                false,
                [],
                "Erstellt")
        ];

#pragma warning disable CA2012 // NSubstitute-Setup auf ValueTask-Rückgabewert von IMediator.Send
        _mediator.Send(Arg.Is<GetHydrantHistoryQuery>(q => q.HydrantId == hydrantId), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Result.Success(entries)));
#pragma warning restore CA2012

        var cut = Render<TelerikRootComponent>(parameters => parameters
            .AddChildContent<HydrantHistoryView>(child => child
                .Add(p => p.HydrantId, hydrantId)));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("inspector-beta");
            cut.Markup.ShouldContain("creator-alpha");
            cut.Markup.ShouldContain("Aktuell");
            cut.Markup.ShouldContain("30.11.2026 05:15:00");
            cut.Markup.ShouldContain("Status: Operational");
            cut.Markup.ShouldContain("Erstellt");
        });
    }

    /// <summary>Prüft, ob die TemporalAsOf-Abfrage per Button den rekonstruierten Hydranten-Stand anzeigt.</summary>
    [Fact(DisplayName = "Zeigt den rekonstruierten Stand bei Klick auf TemporalAsOf-Prüfung an")]
    public async Task ShouldDisplayPointInTimeSnapshotWhenButtonClicked()
    {
        var hydrantId = Guid.NewGuid();
#pragma warning disable CA2012 // NSubstitute-Setup auf ValueTask-Rückgabewert von IMediator.Send
        _mediator.Send(Arg.Is<GetHydrantHistoryQuery>(q => q.HydrantId == hydrantId), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Result.Success<IReadOnlyList<HydrantHistoryEntryDto>>([])));

        var snapshotDto = new HydrantDto(
            hydrantId,
            "UH-901",
            HydrantType.Pillar,
            HydrantStatus.Operational,
            52.52m,
            13.40m,
            100,
            1600,
            "Historienstraße 4",
            null,
            "Damals gültig",
            null,
            DateTimeOffset.UtcNow.AddDays(-2),
            null,
            "AQID");

        _mediator.Send(Arg.Is<GetHydrantAtPointInTimeQuery>(q => q.HydrantId == hydrantId), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Result.Success(snapshotDto)));
#pragma warning restore CA2012

        var cut = Render<TelerikRootComponent>(parameters => parameters
            .AddChildContent<HydrantHistoryView>(child => child
                .Add(p => p.HydrantId, hydrantId)));

        var button = cut.FindAll("button").First(b => b.TextContent.Contains("Zeitpunkt prüfen", StringComparison.Ordinal));
        await button.ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("UH-901");
            cut.Markup.ShouldContain("Historienstraße 4");
            cut.Markup.ShouldContain("Damals gültig");
        });
    }
}
