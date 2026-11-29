using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Common;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

public sealed record GetHydrantByIdQuery(Guid Id) : IQuery<Result<HydrantDto>>;
