using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Hydrants.Dtos;

/// <summary>
/// Represents a temporal history snapshot of a hydrant including actor attribution and field-level differences.
/// </summary>
/// <param name="HydrantId">The unique identifier of the hydrant.</param>
/// <param name="Number">The hydrant identifier number at this version.</param>
/// <param name="Type">The hydrant construction type at this version.</param>
/// <param name="Status">The operational status at this version.</param>
/// <param name="Latitude">The WGS84 latitude at this version.</param>
/// <param name="Longitude">The WGS84 longitude at this version.</param>
/// <param name="NominalDiameterMm">The nominal diameter in millimeters at this version.</param>
/// <param name="FlowRateLitersPerMin">The flow rate in liters per minute at this version.</param>
/// <param name="Street">The street or location description at this version.</param>
/// <param name="LocationHint">The supplemental location hint at this version.</param>
/// <param name="Notes">The free-form notes at this version.</param>
/// <param name="LastInspectedAtUtc">The last inspection timestamp in UTC at this version.</param>
/// <param name="CreatedBy">The user who originally created the hydrant.</param>
/// <param name="UpdatedBy">The user who performed this update, or <c>null</c> for the initial creation snapshot.</param>
/// <param name="ChangedBy">The effective actor (<c>UpdatedBy ?? CreatedBy ?? "system"</c>).</param>
/// <param name="ChangeKind">Whether this snapshot represents creation or an update.</param>
/// <param name="ValidFromUtc">The start timestamp of the temporal validity period in UTC.</param>
/// <param name="ValidToUtc">The end timestamp of the temporal validity period in UTC.</param>
/// <param name="IsCurrent">Indicates whether this snapshot is the active current row (<c>ValidToUtc.Year == 9999</c>).</param>
/// <param name="ChangedFields">The list of fields changed compared to the preceding snapshot.</param>
/// <param name="ChangesSummary">A concise human-readable summary of the changed fields.</param>
public sealed record HydrantHistoryEntryDto(
    Guid HydrantId,
    string Number,
    HydrantType Type,
    HydrantStatus Status,
    decimal Latitude,
    decimal Longitude,
    int? NominalDiameterMm,
    int? FlowRateLitersPerMin,
    string? Street,
    string? LocationHint,
    string? Notes,
    DateTimeOffset? LastInspectedAtUtc,
    string? CreatedBy,
    string? UpdatedBy,
    string ChangedBy,
    HydrantHistoryChangeKind ChangeKind,
    DateTime ValidFromUtc,
    DateTime ValidToUtc,
    bool IsCurrent,
    IReadOnlyList<HydrantFieldChangeDto> ChangedFields,
    string ChangesSummary);
