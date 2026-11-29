namespace HydrantManager.Domain.Common;

public sealed record ConcurrencyConflict(
    Guid EntityId,
    string CurrentRowVersionBase64,
    IReadOnlyList<FieldConflict> Conflicts);
