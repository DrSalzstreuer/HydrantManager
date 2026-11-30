using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Common;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

/// <summary>
/// Fragt die vollständige zeitliche Änderungshistorie eines Hydranten aus der Temporal Table ab.
/// </summary>
/// <param name="HydrantId">Die eindeutige ID des Hydranten.</param>
public sealed record GetHydrantHistoryQuery(Guid HydrantId) : IQuery<Result<IReadOnlyList<HydrantHistoryEntryDto>>>;
