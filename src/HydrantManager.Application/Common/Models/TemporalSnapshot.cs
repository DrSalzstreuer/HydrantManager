using HydrantManager.Domain.Common;

namespace HydrantManager.Application.Common.Models;

/// <summary>
/// Stellt eine zeitlich begrenzte Version einer Domänenentität aus einer Temporal Table dar.
/// </summary>
/// <typeparam name="TEntity">Der Entitätstyp.</typeparam>
/// <param name="Entity">Die rekonstruierte Entitätsinstanz zum Gültigkeitszeitraum.</param>
/// <param name="ValidFromUtc">Der Beginn des Gültigkeitszeitraums in UTC.</param>
/// <param name="ValidToUtc">Das Ende des Gültigkeitszeitraums in UTC (<c>9999-12-31...</c> für den aktuellen Datensatz).</param>
public sealed record TemporalSnapshot<TEntity>(
    TEntity Entity,
    DateTime ValidFromUtc,
    DateTime ValidToUtc)
    where TEntity : Entity;
