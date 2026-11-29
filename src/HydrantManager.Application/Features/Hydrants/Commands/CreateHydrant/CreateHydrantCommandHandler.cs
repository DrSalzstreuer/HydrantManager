using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Mappings;
using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.ValueObjects;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed class CreateHydrantCommandHandler(
    IApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    HydrantMapper mapper)
    : ICommandHandler<CreateHydrantCommand, Result<HydrantDto>>
{
    public async ValueTask<Result<HydrantDto>> Handle(
        CreateHydrantCommand command,
        CancellationToken cancellationToken)
    {
        var numberResult = HydrantNumber.Create(command.Number);
        if (numberResult.IsFailure)
        {
            return Result.Failure<HydrantDto>(numberResult.Error);
        }

        var exists = await dbContext.Hydrants
            .AsNoTracking()
            .AnyAsync(h => h.Number == numberResult.Value, cancellationToken);

        if (exists)
        {
            return Result.Failure<HydrantDto>(Error.Conflict(
                "Hydrant.DuplicateNumber",
                $"A hydrant with number '{numberResult.Value.Value}' already exists."));
        }

        var buildResult = HydrantBuilder.Create()
            .WithNumber(command.Number)
            .OfType(command.Type)
            .WithStatus(command.Status)
            .AtLocation(command.Latitude, command.Longitude)
            .WithTechnicalSpecs(command.NominalDiameterMm, command.FlowRateLitersPerMin)
            .WithAddress(command.Street, command.LocationHint)
            .WithNotes(command.Notes)
            .CreatedOn(dateTimeProvider.UtcNow)
            .Build();

        if (buildResult.IsFailure)
        {
            return Result.Failure<HydrantDto>(buildResult.Error);
        }

        var hydrant = buildResult.Value;
        dbContext.Hydrants.Add(hydrant);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(mapper.ToDto(hydrant));
    }
}
