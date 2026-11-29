using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed record HydrantBaseSnapshot(
    string Number,
    HydrantType Type,
    HydrantStatus Status,
    decimal Latitude,
    decimal Longitude,
    int? NominalDiameterMm,
    int? FlowRateLitersPerMin,
    string? Street,
    string? LocationHint,
    string? Notes);
