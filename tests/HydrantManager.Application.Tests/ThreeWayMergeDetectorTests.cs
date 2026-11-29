using HydrantManager.Application.Common.Concurrency;
using Shouldly;
using Xunit;

namespace HydrantManager.Application.Tests;

public sealed class ThreeWayMergeDetectorTests
{
    /// <summary>Prüft, ob der Client-Wert übernommen wird, wenn nur der Client geändert hat.</summary>
    [Fact(DisplayName = "Übernimmt Client-Wert, wenn nur der Client das Feld geändert hat")]
    public void Resolve_Should_Take_Client_Value_When_Only_Client_Changed()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "Neu", "Alt"));

        resolution.Conflict.ShouldBeNull();
        resolution.ResolvedValue.ShouldBe("Neu");
    }

    /// <summary>Prüft, ob der aktuelle Datenbank-Wert erhalten bleibt, wenn nur die Datenbank geändert wurde.</summary>
    [Fact(DisplayName = "Behält DB-Wert bei, wenn nur ein anderer Benutzer in der DB geändert hat")]
    public void Resolve_Should_Keep_Database_Value_When_Only_Database_Changed()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "Alt", "DbNeu"));

        resolution.Conflict.ShouldBeNull();
        resolution.ResolvedValue.ShouldBe("DbNeu");
    }

    /// <summary>Prüft, ob bei unterschiedlichen Änderungen beider Seiten ein Feld-Konflikt gemeldet wird.</summary>
    [Fact(DisplayName = "Erzeugt FieldConflict, wenn Client und DB dasselbe Feld abweichend ändern")]
    public void Resolve_Should_Return_Conflict_When_Both_Changed_Differently()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "ClientNeu", "DbNeu"));

        var conflict = resolution.Conflict.ShouldNotBeNull();
        conflict.FieldName.ShouldBe("Street");
        conflict.BaseValue.ShouldBe("Alt");
        conflict.IncomingValue.ShouldBe("ClientNeu");
        conflict.CurrentDatabaseValue.ShouldBe("DbNeu");
    }

    /// <summary>Prüft, ob identische gleichzeitige Änderungen beider Seiten konfliktfrei aufgelöst werden.</summary>
    [Fact(DisplayName = "Löst identische parallele Änderungen beider Seiten ohne Konflikt auf")]
    public void Resolve_Should_Not_Conflict_When_Both_Changed_To_Same_Value()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "Gleich", "Gleich"));

        resolution.Conflict.ShouldBeNull();
        resolution.ResolvedValue.ShouldBe("Gleich");
    }
}
