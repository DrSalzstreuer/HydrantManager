namespace HydrantManager.Domain.Common;

public readonly record struct FieldConflict(
    string FieldName,
    string? BaseValue,
    string? IncomingValue,
    string? CurrentDatabaseValue);
