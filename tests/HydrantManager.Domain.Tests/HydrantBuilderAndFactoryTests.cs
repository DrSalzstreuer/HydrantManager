using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.Events;
using Shouldly;
using Xunit;

namespace HydrantManager.Domain.Tests;

public sealed class HydrantBuilderAndFactoryTests
{
    /// <summary>Prüft, ob der HydrantBuilder die Nummer normalisiert und ein HydrantCreatedEvent auslöst.</summary>
    [Fact(DisplayName = "Erzeugt Hydrant mit normalisierter Nummer und HydrantCreatedEvent")]
    public void Build_Should_Create_Hydrant_With_Normalized_Number_And_CreatedEvent()
    {
        var now = new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

        var result = HydrantBuilder.Create()
            .WithNumber("  uh-42  ")
            .OfType(HydrantType.Underground)
            .WithStatus(HydrantStatus.Operational)
            .AtLocation(52.520008m, 13.404954m)
            .WithTechnicalSpecs(100, 1600)
            .WithAddress("Alexanderplatz 1", "Nordseite")
            .CreatedOn(now)
            .Build();

        result.IsSuccess.ShouldBeTrue();
        result.Value.Number.Value.ShouldBe("UH-42");
        result.Value.DomainEvents.Count.ShouldBe(1);
        result.Value.DomainEvents.Single().ShouldBeOfType<HydrantCreatedEvent>();
    }

    /// <summary>Prüft, ob ein Hydrant ohne Standortangabe mit Validierungsfehler abgelehnt wird.</summary>
    [Fact(DisplayName = "Schlägt fehl, wenn kein Standort für den Hydranten angegeben wurde")]
    public void Build_Should_Fail_When_Location_Is_Missing()
    {
        var result = HydrantBuilder.Create()
            .WithNumber("UH-99")
            .Build();

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        result.Error.Code.ShouldBe("Hydrant.LocationRequired");
    }

    /// <summary>Prüft, ob ein ungültiger Nenndurchmesser zu einem Validierungsfehler führt.</summary>
    [Fact(DisplayName = "Schlägt fehl, wenn der Nenndurchmesser kleiner oder gleich 0 ist")]
    public void Build_Should_Fail_When_Diameter_Is_Invalid()
    {
        var result = HydrantBuilder.Create()
            .WithNumber("UH-99")
            .AtLocation(52.52m, 13.40m)
            .WithTechnicalSpecs(0, 1000)
            .Build();

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Hydrant.InvalidDiameter");
    }
}
