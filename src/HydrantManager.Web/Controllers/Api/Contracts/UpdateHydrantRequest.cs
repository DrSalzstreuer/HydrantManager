using HydrantManager.Application.Features.Hydrants.Commands;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Web.Controllers.Api;

public sealed record UpdateHydrantRequest(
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
    string ExpectedRowVersion,
    HydrantBaseSnapshot? BaseSnapshot = null,
    bool ForceOverwrite = false);
