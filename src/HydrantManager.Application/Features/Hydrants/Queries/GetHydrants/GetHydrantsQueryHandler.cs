using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Mappings;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Hydrants.Queries;

public sealed class GetHydrantsQueryHandler(
    IApplicationDbContext dbContext,
    HydrantMapper mapper)
    : IQueryHandler<GetHydrantsQuery, IReadOnlyList<HydrantDto>>
{
    public async ValueTask<IReadOnlyList<HydrantDto>> Handle(
        GetHydrantsQuery query,
        CancellationToken cancellationToken)
    {
        var dbQuery = dbContext.Hydrants.AsNoTracking();

        if (query.Status.HasValue)
        {
            dbQuery = dbQuery.Where(h => h.Status == query.Status.Value);
        }

        if (query.Type.HasValue)
        {
            dbQuery = dbQuery.Where(h => h.Type == query.Type.Value);
        }

        var hydrants = await dbQuery
            .OrderBy(h => h.Street)
            .ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim();
            hydrants = hydrants
                .Where(h =>
                    h.Number.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (h.Street?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || (h.LocationHint?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return hydrants.Select(mapper.ToDto).ToList();
    }
}
