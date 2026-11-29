using HydrantManager.Domain.ValueObjects;
using Shouldly;
using Xunit;

namespace HydrantManager.Domain.Tests;

public sealed class GeoLocationTests
{
    [Fact]
    public void Create_Should_Succeed_And_Round_Coordinates()
    {
        var result = GeoLocation.Create(52.52000812m, 13.40495434m);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Latitude.ShouldBe(52.520008m);
        result.Value.Longitude.ShouldBe(13.404954m);
    }

    [Theory]
    [InlineData(-90.1, 13.4)]
    [InlineData(90.1, 13.4)]
    public void Create_Should_Fail_When_Latitude_OutOfRange(double lat, double lon)
    {
        var result = GeoLocation.Create((decimal)lat, (decimal)lon);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("GeoLocation.InvalidLatitude");
    }

    [Theory]
    [InlineData(52.5, -180.1)]
    [InlineData(52.5, 180.1)]
    public void Create_Should_Fail_When_Longitude_OutOfRange(double lat, double lon)
    {
        var result = GeoLocation.Create((decimal)lat, (decimal)lon);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("GeoLocation.InvalidLongitude");
    }
}
