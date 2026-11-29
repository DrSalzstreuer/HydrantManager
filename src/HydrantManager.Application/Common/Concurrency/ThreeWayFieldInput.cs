namespace HydrantManager.Application.Common.Concurrency;

public readonly record struct ThreeWayFieldInput<T>(
    string FieldName,
    T BaseValue,
    T IncomingValue,
    T CurrentDatabaseValue,
    Func<T, string?>? Formatter = null);
