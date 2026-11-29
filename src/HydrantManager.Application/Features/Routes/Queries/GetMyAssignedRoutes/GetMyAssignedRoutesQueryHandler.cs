using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Routes.Queries;

public sealed class GetMyAssignedRoutesQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetMyAssignedRoutesQuery, IReadOnlyList<AssignedRouteDto>>
{
    public async ValueTask<IReadOnlyList<AssignedRouteDto>> Handle(
        GetMyAssignedRoutesQuery query,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.UserId.HasValue)
        {
            return [];
        }

        var targetDate = query.Date ?? dateTimeProvider.TodayUtc;
        var userId = currentUser.UserId.Value;

        var routes = await dbContext.MaintenanceRoutes
            .AsNoTracking()
            .Include(r => r.Stops)
            .Include(r => r.Assignments)
            .Where(r => r.ScheduledDate == targetDate
                        && r.Status != RouteStatus.Cancelled
                        && r.Assignments.Any(a => a.UserId == userId))
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var hydrantIds = routes
            .SelectMany(r => r.Stops.Select(s => s.HydrantId))
            .Distinct()
            .ToList();

        var hydrantsById = await dbContext.Hydrants
            .AsNoTracking()
            .Where(h => hydrantIds.Contains(h.Id))
            .ToDictionaryAsync(h => h.Id, cancellationToken);

        return routes.Select(r =>
        {
            var orderedStops = r.Stops
                .OrderBy(s => s.SortOrder)
                .Select(s =>
                {
                    hydrantsById.TryGetValue(s.HydrantId, out var hydrant);
                    return new AssignedRouteStopDto(
                        s.Id,
                        s.HydrantId,
                        hydrant?.Number.Value ?? "?",
                        hydrant?.Street,
                        hydrant?.Location.Latitude ?? 0m,
                        hydrant?.Location.Longitude ?? 0m,
                        s.SortOrder,
                        s.Status);
                })
                .ToList();

            var completedCount = orderedStops.Count(s => s.Status == RouteStopStatus.Completed);

            return new AssignedRouteDto(
                r.Id,
                r.Name,
                r.ScheduledDate,
                r.Status,
                r.Notes,
                orderedStops.Count,
                completedCount,
                orderedStops);
        }).ToList();
    }
}
