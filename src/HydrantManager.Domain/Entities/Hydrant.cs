using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.Events;
using HydrantManager.Domain.ValueObjects;

namespace HydrantManager.Domain.Entities;

public sealed class Hydrant : AggregateRoot
{
    private Hydrant()
    {
    }

    private Hydrant(
        Guid id,
        HydrantNumber number,
        HydrantType type,
        HydrantStatus status,
        GeoLocation location,
        int? nominalDiameterMm,
        int? flowRateLitersPerMin,
        string? street,
        string? locationHint,
        string? notes) : base(id)
    {
        Number = number;
        Type = type;
        Status = status;
        Location = location;
        NominalDiameterMm = nominalDiameterMm;
        FlowRateLitersPerMin = flowRateLitersPerMin;
        Street = street;
        LocationHint = locationHint;
        Notes = notes;
    }

    public HydrantNumber Number { get; private set; }
    public HydrantType Type { get; private set; }
    public HydrantStatus Status { get; private set; }
    public GeoLocation Location { get; private set; } = null!;
    public int? NominalDiameterMm { get; private set; }
    public int? FlowRateLitersPerMin { get; private set; }
    public string? Street { get; private set; }
    public string? LocationHint { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset? LastInspectedAtUtc { get; private set; }

    public static Result<Hydrant> Create(
        HydrantNumber number,
        HydrantType type,
        HydrantStatus status,
        GeoLocation location,
        int? nominalDiameterMm = null,
        int? flowRateLitersPerMin = null,
        string? street = null,
        string? locationHint = null,
        string? notes = null,
        DateTimeOffset? createdOnUtc = null)
    {
        var validationResult = ValidateTechnicalSpecs(nominalDiameterMm, flowRateLitersPerMin);
        if (validationResult.IsFailure)
        {
            return Result.Failure<Hydrant>(validationResult.Error);
        }

        var hydrant = new Hydrant(
            Guid.NewGuid(),
            number,
            type,
            status,
            location,
            nominalDiameterMm,
            flowRateLitersPerMin,
            street?.Trim(),
            locationHint?.Trim(),
            notes?.Trim());

        hydrant.RaiseDomainEvent(new HydrantCreatedEvent(
            hydrant.Id,
            hydrant.Number.Value,
            createdOnUtc ?? DateTimeOffset.UtcNow));

        return Result.Success(hydrant);
    }

    public Result UpdateDetails(
        HydrantNumber number,
        HydrantType type,
        HydrantStatus status,
        GeoLocation location,
        int? nominalDiameterMm,
        int? flowRateLitersPerMin,
        string? street,
        string? locationHint,
        string? notes,
        DateTimeOffset? updatedOnUtc = null)
    {
        var validationResult = ValidateTechnicalSpecs(nominalDiameterMm, flowRateLitersPerMin);
        if (validationResult.IsFailure)
        {
            return validationResult;
        }

        Number = number;
        Type = type;
        Status = status;
        Location = location;
        NominalDiameterMm = nominalDiameterMm;
        FlowRateLitersPerMin = flowRateLitersPerMin;
        Street = street?.Trim();
        LocationHint = locationHint?.Trim();
        Notes = notes?.Trim();

        RaiseDomainEvent(new HydrantUpdatedEvent(
            Id,
            Number.Value,
            Status,
            updatedOnUtc ?? DateTimeOffset.UtcNow));

        return Result.Success();
    }

    public void MarkInspected(DateTimeOffset inspectedAtUtc, HydrantStatus resultingStatus)
    {
        LastInspectedAtUtc = inspectedAtUtc;
        Status = resultingStatus;
        RaiseDomainEvent(new HydrantUpdatedEvent(Id, Number.Value, Status, inspectedAtUtc));
    }

    private static Result ValidateTechnicalSpecs(int? nominalDiameterMm, int? flowRateLitersPerMin)
    {
        if (nominalDiameterMm is <= 0 or > 1000)
        {
            return Result.Failure(Error.Validation(
                "Hydrant.InvalidDiameter",
                "Nominal diameter must be between 1 and 1000 mm."));
        }

        if (flowRateLitersPerMin is <= 0 or > 20000)
        {
            return Result.Failure(Error.Validation(
                "Hydrant.InvalidFlowRate",
                "Flow rate must be between 1 and 20000 l/min."));
        }

        return Result.Success();
    }
}
