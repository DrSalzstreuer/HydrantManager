using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Routes.Queries;

public sealed record AssignedRouteStopDto(
    Guid StopId,
    Guid HydrantId,
    string HydrantNumber,
    string? Street,
    decimal Latitude,
    decimal Longitude,
    int SortOrder,
    RouteStopStatus Status);
