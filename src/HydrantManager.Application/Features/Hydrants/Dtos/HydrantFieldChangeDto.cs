namespace HydrantManager.Application.Features.Hydrants.Dtos;

/// <summary>
/// Represents a single field-level change between two consecutive temporal snapshots of a hydrant.
/// </summary>
/// <param name="FieldName">The logical field name that changed.</param>
/// <param name="OldValue">The previous formatted field value, if any.</param>
/// <param name="NewValue">The updated formatted field value, if any.</param>
public sealed record HydrantFieldChangeDto(
    string FieldName,
    string? OldValue,
    string? NewValue);
