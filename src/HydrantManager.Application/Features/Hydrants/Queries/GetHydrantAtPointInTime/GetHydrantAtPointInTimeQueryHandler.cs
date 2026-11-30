using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Mappings;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

/// <summary>
/// Verarbeitet <see cref="GetHydrantAtPointInTimeQuery"/> per <c>TemporalAsOf</c>.
/// </summary>
public sealed class GetHydrantAtPointInTimeQueryHandler(
    IApplicationDbContext dbContext,
    HydrantMapper mapper)
    : IQueryHandler<GetHydrantAtPointInTimeQuery, Result<HydrantDto>>
{
    public async ValueTask<Result<HydrantDto>> Handle(
        GetHydrantAtPointInTimeQuery query,
        CancellationToken cancellationToken)
    {
        var hydrant = await dbContext.GetTemporalAsOfAsync<Hydrant>(
            query.HydrantId,
            query.PointInTimeUtc.UtcDateTime,
            cancellationToken);

        if (hydrant is null)
        {
            return Result.Failure<HydrantDto>(
                Error.NotFound(
                    "Hydrant.NotFound",
                    $"Hydrant '{query.HydrantId}' was not found at {query.PointInTimeUtc:O}."));
        }

        return Result.Success(mapper.ToDto(hydrant));
    }
}
