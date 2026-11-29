using HydrantManager.Application.Common.Concurrency;
using Shouldly;
using Xunit;

namespace HydrantManager.Application.Tests;

public sealed class ThreeWayMergeDetectorTests
{
    [Fact]
    public void Resolve_Should_Take_Client_Value_When_Only_Client_Changed()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "Neu", "Alt"));

        resolution.Conflict.ShouldBeNull();
        resolution.ResolvedValue.ShouldBe("Neu");
    }

    [Fact]
    public void Resolve_Should_Keep_Database_Value_When_Only_Database_Changed()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "Alt", "DbNeu"));

        resolution.Conflict.ShouldBeNull();
        resolution.ResolvedValue.ShouldBe("DbNeu");
    }

    [Fact]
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

    [Fact]
    public void Resolve_Should_Not_Conflict_When_Both_Changed_To_Same_Value()
    {
        var resolution = ThreeWayMergeDetector.Resolve(
            new ThreeWayFieldInput<string?>("Street", "Alt", "Gleich", "Gleich"));

        resolution.Conflict.ShouldBeNull();
        resolution.ResolvedValue.ShouldBe("Gleich");
    }
}
