using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Routes.Queries;

public sealed record AssignedRouteDto(
    Guid Id,
    string Name,
    DateOnly ScheduledDate,
    RouteStatus Status,
    string? Notes,
    int TotalStops,
    int CompletedStops,
    IReadOnlyList<AssignedRouteStopDto> Stops);
