using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Enums;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

public sealed record GetHydrantMapPointsQuery(
    HydrantStatus? Status = null,
    bool OnlyAssignedToCurrentUserToday = false) : IQuery<IReadOnlyList<HydrantMapPointDto>>;
