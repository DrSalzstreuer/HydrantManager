using System.Globalization;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using Mediator;

namespace HydrantManager.Application.Features.Hydrants.Queries;

/// <summary>
/// Verarbeitet <see cref="GetHydrantHistoryQuery"/> und berechnet chronologische Feld-Diffs je Temporal-Version.
/// </summary>
public sealed class GetHydrantHistoryQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetHydrantHistoryQuery, Result<IReadOnlyList<HydrantHistoryEntryDto>>>
{
    public async ValueTask<Result<IReadOnlyList<HydrantHistoryEntryDto>>> Handle(
        GetHydrantHistoryQuery query,
        CancellationToken cancellationToken)
    {
        var snapshots = await dbContext.GetTemporalHistoryAsync<Hydrant>(query.HydrantId, cancellationToken);
        if (snapshots.Count == 0)
        {
            return Result.Failure<IReadOnlyList<HydrantHistoryEntryDto>>(
                Error.NotFound("Hydrant.NotFound", $"Hydrant '{query.HydrantId}' was not found."));
        }

        var chronological = snapshots
            .OrderBy(s => s.ValidFromUtc)
            .ThenBy(s => s.ValidToUtc)
            .ToList();

        var entries = new List<HydrantHistoryEntryDto>(chronological.Count);
        for (var i = 0; i < chronological.Count; i++)
        {
            var snapshot = chronological[i];
            var current = snapshot.Entity;
            var previous = i > 0 ? chronological[i - 1].Entity : null;

            var changeKind = i == 0
                ? HydrantHistoryChangeKind.Created
                : HydrantHistoryChangeKind.Updated;

            IReadOnlyList<HydrantFieldChangeDto> changedFields = previous is null
                ? []
                : ComputeFieldChanges(previous, current);

            var changedBy = ResolveActor(current.UpdatedBy, current.CreatedBy);
            var isCurrent = snapshot.ValidToUtc.Year == 9999;
            var summary = BuildSummary(changeKind, changedFields);

            entries.Add(new HydrantHistoryEntryDto(
                current.Id,
                current.Number.Value,
                current.Type,
                current.Status,
                current.Location.Latitude,
                current.Location.Longitude,
                current.NominalDiameterMm,
                current.FlowRateLitersPerMin,
                current.Street,
                current.LocationHint,
                current.Notes,
                current.LastInspectedAtUtc,
                current.CreatedBy,
                current.UpdatedBy,
                changedBy,
                changeKind,
                snapshot.ValidFromUtc,
                snapshot.ValidToUtc,
                isCurrent,
                changedFields,
                summary));
        }

        entries.Reverse();
        return Result.Success<IReadOnlyList<HydrantHistoryEntryDto>>(entries);
    }

    private static List<HydrantFieldChangeDto> ComputeFieldChanges(Hydrant previous, Hydrant current)
    {
        var changes = new List<HydrantFieldChangeDto>();

        AddIfChanged(changes, nameof(Hydrant.Number), previous.Number.Value, current.Number.Value);
        AddIfChanged(changes, nameof(Hydrant.Type), previous.Type.ToString(), current.Type.ToString());
        AddIfChanged(changes, nameof(Hydrant.Status), previous.Status.ToString(), current.Status.ToString());
        AddIfChanged(
            changes,
            nameof(Hydrant.Location.Latitude),
            previous.Location.Latitude.ToString("F6", CultureInfo.InvariantCulture),
            current.Location.Latitude.ToString("F6", CultureInfo.InvariantCulture));
        AddIfChanged(
            changes,
            nameof(Hydrant.Location.Longitude),
            previous.Location.Longitude.ToString("F6", CultureInfo.InvariantCulture),
            current.Location.Longitude.ToString("F6", CultureInfo.InvariantCulture));
        AddIfChanged(
            changes,
            nameof(Hydrant.NominalDiameterMm),
            previous.NominalDiameterMm?.ToString(CultureInfo.InvariantCulture),
            current.NominalDiameterMm?.ToString(CultureInfo.InvariantCulture));
        AddIfChanged(
            changes,
            nameof(Hydrant.FlowRateLitersPerMin),
            previous.FlowRateLitersPerMin?.ToString(CultureInfo.InvariantCulture),
            current.FlowRateLitersPerMin?.ToString(CultureInfo.InvariantCulture));
        AddIfChanged(changes, nameof(Hydrant.Street), previous.Street, current.Street);
        AddIfChanged(changes, nameof(Hydrant.LocationHint), previous.LocationHint, current.LocationHint);
        AddIfChanged(changes, nameof(Hydrant.Notes), previous.Notes, current.Notes);
        AddIfChanged(
            changes,
            nameof(Hydrant.LastInspectedAtUtc),
            previous.LastInspectedAtUtc?.ToString("O", CultureInfo.InvariantCulture),
            current.LastInspectedAtUtc?.ToString("O", CultureInfo.InvariantCulture));

        return changes;
    }

    private static void AddIfChanged(
        List<HydrantFieldChangeDto> changes,
        string fieldName,
        string? oldValue,
        string? newValue)
    {
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            changes.Add(new HydrantFieldChangeDto(fieldName, oldValue, newValue));
        }
    }

    private static string BuildSummary(
        HydrantHistoryChangeKind changeKind,
        IReadOnlyList<HydrantFieldChangeDto> changedFields)
    {
        if (changeKind == HydrantHistoryChangeKind.Created)
        {
            return "Erstellt";
        }

        if (changedFields.Count == 0)
        {
            return "Metadaten aktualisiert";
        }

        return string.Join(
            ", ",
            changedFields.Select(f => $"{f.FieldName}: {f.OldValue ?? "—"} → {f.NewValue ?? "—"}"));
    }

    private static string ResolveActor(string? updatedBy, string? createdBy)
    {
        if (!string.IsNullOrWhiteSpace(updatedBy))
        {
            return updatedBy;
        }

        if (!string.IsNullOrWhiteSpace(createdBy))
        {
            return createdBy;
        }

        return "system";
    }
}
