using HydrantManager.Domain.Common;

namespace HydrantManager.Domain.ValueObjects;

public sealed record GeoLocation
{
    private GeoLocation()
    {
    }

    private GeoLocation(decimal latitude, decimal longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public decimal Latitude { get; private set; }
    public decimal Longitude { get; private set; }

    public static Result<GeoLocation> Create(decimal latitude, decimal longitude)
    {
        if (latitude is < -90m or > 90m)
        {
            return Result.Failure<GeoLocation>(
                Error.Validation("GeoLocation.InvalidLatitude", "Latitude must be between -90 and 90."));
        }

        if (longitude is < -180m or > 180m)
        {
            return Result.Failure<GeoLocation>(
                Error.Validation("GeoLocation.InvalidLongitude", "Longitude must be between -180 and 180."));
        }

        return Result.Success(new GeoLocation(decimal.Round(latitude, 6), decimal.Round(longitude, 6)));
    }
}
