using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed class DeleteHydrantCommandHandler(IApplicationDbContext dbContext)
    : ICommandHandler<DeleteHydrantCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteHydrantCommand command, CancellationToken cancellationToken)
    {
        var hydrant = await dbContext.Hydrants
            .FirstOrDefaultAsync(h => h.Id == command.Id, cancellationToken);

        if (hydrant is null)
        {
            return Result.Failure(Error.NotFound("Hydrant.NotFound", $"Hydrant '{command.Id}' was not found."));
        }

        var hasInspections = await dbContext.InspectionReports
            .AsNoTracking()
            .AnyAsync(i => i.HydrantId == command.Id, cancellationToken);

        if (hasInspections)
        {
            return Result.Failure(Error.Conflict(
                "Hydrant.HasInspectionHistory",
                "Hydrant has inspection reports and cannot be deleted. Set its status to OutOfService instead."));
        }

        dbContext.Hydrants.Remove(hydrant);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
