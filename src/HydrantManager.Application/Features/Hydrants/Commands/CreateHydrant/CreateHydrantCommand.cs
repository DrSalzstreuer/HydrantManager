using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed record CreateHydrantCommand(
    string Number,
    HydrantType Type,
    HydrantStatus Status,
    decimal Latitude,
    decimal Longitude,
    int? NominalDiameterMm,
    int? FlowRateLitersPerMin,
    string? Street,
    string? LocationHint,
    string? Notes) : ICommand<Result<HydrantDto>>;
