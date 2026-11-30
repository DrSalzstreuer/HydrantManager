namespace HydrantManager.Application.Features.Hydrants.Dtos;

/// <summary>
/// Represents the kind of temporal version recorded for a hydrant.
/// </summary>
public enum HydrantHistoryChangeKind
{
    /// <summary>
    /// Initial creation of the hydrant record.
    /// </summary>
    Created = 1,

    /// <summary>
    /// Subsequent modification of one or more hydrant fields.
    /// </summary>
    Updated = 2
}
