using HydrantManager.Application.Common.Interfaces;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Inspections.Queries;

public sealed class GetRecentInspectionsQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetRecentInspectionsQuery, IReadOnlyList<InspectionSummaryDto>>
{
    public async ValueTask<IReadOnlyList<InspectionSummaryDto>> Handle(
        GetRecentInspectionsQuery query,
        CancellationToken cancellationToken)
    {
        var take = Math.Clamp(query.Take, 1, 200);

        var reports = await dbContext.InspectionReports
            .AsNoTracking()
            .Include(r => r.Answers)
            .Include(r => r.Photos)
            .OrderByDescending(r => r.StartedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);

        var hydrantIds = reports.Select(r => r.HydrantId).Distinct().ToList();
        var hydrantNumbers = await dbContext.Hydrants
            .AsNoTracking()
            .Where(h => hydrantIds.Contains(h.Id))
            .ToDictionaryAsync(h => h.Id, h => h.Number.Value, cancellationToken);

        return reports.Select(r => new InspectionSummaryDto(
            r.Id,
            r.HydrantId,
            hydrantNumbers.GetValueOrDefault(r.HydrantId, "?"),
            r.Status,
            r.ResultingHydrantStatus,
            r.StartedAtUtc,
            r.CompletedAtUtc,
            r.SubmittedToAuthorityAtUtc,
            r.Answers.Count,
            r.Photos.Count)).ToList();
    }
}
