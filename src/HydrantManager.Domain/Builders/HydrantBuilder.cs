using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.ValueObjects;

namespace HydrantManager.Domain.Builders;

public sealed class HydrantBuilder
{
    private string? _number;
    private HydrantType _type = HydrantType.Underground;
    private HydrantStatus _status = HydrantStatus.Operational;
    private decimal _latitude;
    private decimal _longitude;
    private bool _hasLocation;
    private int? _nominalDiameterMm;
    private int? _flowRateLitersPerMin;
    private string? _street;
    private string? _locationHint;
    private string? _notes;
    private DateTimeOffset? _createdOnUtc;

    public static HydrantBuilder Create() => new();

    public HydrantBuilder WithNumber(string number)
    {
        _number = number;
        return this;
    }

    public HydrantBuilder OfType(HydrantType type)
    {
        _type = type;
        return this;
    }

    public HydrantBuilder WithStatus(HydrantStatus status)
    {
        _status = status;
        return this;
    }

    public HydrantBuilder AtLocation(decimal latitude, decimal longitude)
    {
        _latitude = latitude;
        _longitude = longitude;
        _hasLocation = true;
        return this;
    }

    public HydrantBuilder WithTechnicalSpecs(int? nominalDiameterMm, int? flowRateLitersPerMin)
    {
        _nominalDiameterMm = nominalDiameterMm;
        _flowRateLitersPerMin = flowRateLitersPerMin;
        return this;
    }

    public HydrantBuilder WithAddress(string? street, string? locationHint = null)
    {
        _street = street;
        _locationHint = locationHint;
        return this;
    }

    public HydrantBuilder WithNotes(string? notes)
    {
        _notes = notes;
        return this;
    }

    public HydrantBuilder CreatedOn(DateTimeOffset createdOnUtc)
    {
        _createdOnUtc = createdOnUtc;
        return this;
    }

    public Result<Hydrant> Build()
    {
        var numberResult = HydrantNumber.Create(_number);
        if (numberResult.IsFailure)
        {
            return Result.Failure<Hydrant>(numberResult.Error);
        }

        if (!_hasLocation)
        {
            return Result.Failure<Hydrant>(
                Error.Validation("Hydrant.LocationRequired", "GeoLocation must be provided."));
        }

        var locationResult = GeoLocation.Create(_latitude, _longitude);
        if (locationResult.IsFailure)
        {
            return Result.Failure<Hydrant>(locationResult.Error);
        }

        return Hydrant.Create(
            numberResult.Value,
            _type,
            _status,
            locationResult.Value,
            _nominalDiameterMm,
            _flowRateLitersPerMin,
            _street,
            _locationHint,
            _notes,
            _createdOnUtc);
    }
}
