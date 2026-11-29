using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Hydrants.Dtos;

public sealed record HydrantDto(
    Guid Id,
    string Number,
    HydrantType Type,
    HydrantStatus Status,
    decimal Latitude,
    decimal Longitude,
    int? NominalDiameterMm,
    int? FlowRateLitersPerMin,
    string? Street,
    string? LocationHint,
    string? Notes,
    DateTimeOffset? LastInspectedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    string RowVersion);
