using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Enums;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

public sealed record GetHydrantsQuery(
    string? SearchTerm = null,
    HydrantStatus? Status = null,
    HydrantType? Type = null) : IQuery<IReadOnlyList<HydrantDto>>;
