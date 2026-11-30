using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Common;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

/// <summary>
/// Fragt den Zustand eines Hydranten zu einem bestimmten UTC-Zeitpunkt via <c>TemporalAsOf</c> ab.
/// </summary>
/// <param name="HydrantId">Die eindeutige ID des Hydranten.</param>
/// <param name="PointInTimeUtc">Der abgefragte Zeitpunkt in UTC.</param>
public sealed record GetHydrantAtPointInTimeQuery(
    Guid HydrantId,
    DateTimeOffset PointInTimeUtc) : IQuery<Result<HydrantDto>>;
