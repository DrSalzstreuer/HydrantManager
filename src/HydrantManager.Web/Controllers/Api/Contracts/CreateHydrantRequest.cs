using HydrantManager.Domain.Enums;

namespace HydrantManager.Web.Controllers.Api;

public sealed record CreateHydrantRequest(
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
