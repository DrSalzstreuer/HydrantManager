using Mediator;

namespace HydrantManager.Application.Features.Routes.Queries;

public sealed record GetMyAssignedRoutesQuery(DateOnly? Date = null) : IQuery<IReadOnlyList<AssignedRouteDto>>;
