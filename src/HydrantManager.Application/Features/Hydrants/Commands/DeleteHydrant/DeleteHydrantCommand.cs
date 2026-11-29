using HydrantManager.Domain.Common;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed record DeleteHydrantCommand(Guid Id) : ICommand<Result>;
