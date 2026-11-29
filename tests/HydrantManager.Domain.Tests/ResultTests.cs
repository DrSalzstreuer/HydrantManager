using HydrantManager.Domain.Common;
using Shouldly;
using Xunit;

namespace HydrantManager.Domain.Tests;

public sealed class ResultTests
{
    /// <summary>Prüft die Verkettung von Map und Bind bei erfolgreichem Result.</summary>
    [Fact(DisplayName = "Transformiert Erfolgs-Werte sauber über Map und Bind")]
    public void Map_And_Bind_Should_Transform_Success_Values()
    {
        var result = Result.Success(21)
            .Map(x => x * 2)
            .Bind(x => Result.Success(x.ToString()));

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe("42");
    }

    /// <summary>Prüft, ob Fehler im Result ohne Aufruf von Map weiterpropagiert werden.</summary>
    [Fact(DisplayName = "Propagiert Fehler weiter, ohne den Map-Selektor auszuführen")]
    public void Failure_Should_Propagate_Error_Without_Running_Mapper()
    {
        var error = Error.NotFound("Test.NotFound", "Missing");
        var mapped = Result.Failure<int>(error).Map(x => x * 2);

        mapped.IsFailure.ShouldBeTrue();
        mapped.Error.ShouldBe(error);
    }

    /// <summary>Prüft, ob Konflikt-Details korrekt am Error.Concurrency hinterlegt werden.</summary>
    [Fact(DisplayName = "Hängt Feld-Konfliktdetails korrekt an Error.Concurrency an")]
    public void Concurrency_Error_Should_Carry_Conflict_Details()
    {
        var details = new ConcurrencyConflict(
            Guid.NewGuid(),
            "AQID",
            [new FieldConflict("Street", "Alt", "NeuA", "NeuB")]);

        var err = Error.Concurrency("Hydrant.ConcurrencyConflict", "Conflict", details);

        err.Type.ShouldBe(ErrorType.ConcurrencyConflict);
        err.ConcurrencyDetails.ShouldNotBeNull();
        err.ConcurrencyDetails.Conflicts.Count.ShouldBe(1);
    }
}
