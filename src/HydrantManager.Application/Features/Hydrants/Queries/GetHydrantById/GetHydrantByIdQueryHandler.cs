using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Mappings;
using HydrantManager.Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Hydrants.Queries;

public sealed class GetHydrantByIdQueryHandler(
    IApplicationDbContext dbContext,
    HydrantMapper mapper)
    : IQueryHandler<GetHydrantByIdQuery, Result<HydrantDto>>
{
    public async ValueTask<Result<HydrantDto>> Handle(
        GetHydrantByIdQuery query,
        CancellationToken cancellationToken)
    {
        var hydrant = await dbContext.Hydrants
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == query.Id, cancellationToken);

        if (hydrant is null)
        {
            return Result.Failure<HydrantDto>(
                Error.NotFound("Hydrant.NotFound", $"Hydrant '{query.Id}' was not found."));
        }

        return Result.Success(mapper.ToDto(hydrant));
    }
}
