using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Hydrants.Queries;

public sealed class GetHydrantMapPointsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    IDateTimeProvider dateTimeProvider)
    : IQueryHandler<GetHydrantMapPointsQuery, IReadOnlyList<HydrantMapPointDto>>
{
    public async ValueTask<IReadOnlyList<HydrantMapPointDto>> Handle(
        GetHydrantMapPointsQuery query,
        CancellationToken cancellationToken)
    {
        HashSet<Guid> assignedHydrantIds = [];

        if (currentUser.IsAuthenticated && currentUser.UserId.HasValue)
        {
            var today = dateTimeProvider.TodayUtc;
            var ids = await dbContext.MaintenanceRoutes
                .AsNoTracking()
                .Where(r => r.ScheduledDate == today
                            && r.Status != RouteStatus.Cancelled
                            && r.Assignments.Any(a => a.UserId == currentUser.UserId.Value))
                .SelectMany(r => r.Stops.Select(s => s.HydrantId))
                .Distinct()
                .ToListAsync(cancellationToken);

            assignedHydrantIds = ids.ToHashSet();
        }

        var hydrantsQuery = dbContext.Hydrants.AsNoTracking();
        if (query.Status.HasValue)
        {
            hydrantsQuery = hydrantsQuery.Where(h => h.Status == query.Status.Value);
        }

        var hydrants = await hydrantsQuery.ToListAsync(cancellationToken);

        return hydrants
            .Select(h => new HydrantMapPointDto(
                h.Id,
                h.Number.Value,
                h.Type,
                h.Status,
                h.Location.Latitude,
                h.Location.Longitude,
                h.Street,
                h.LocationHint,
                assignedHydrantIds.Contains(h.Id)))
            .Where(p => !query.OnlyAssignedToCurrentUserToday || p.AssignedToCurrentUserToday)
            .ToList();
    }
}
