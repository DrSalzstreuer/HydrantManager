using HydrantManager.Domain.Common;

namespace HydrantManager.Application.Common.Concurrency;

public static class ThreeWayMergeDetector
{
    public static ThreeWayFieldResolution<T> Resolve<T>(ThreeWayFieldInput<T> input)
    {
        var comparer = EqualityComparer<T>.Default;
        var clientChanged = !comparer.Equals(input.IncomingValue, input.BaseValue);
        var databaseChanged = !comparer.Equals(input.CurrentDatabaseValue, input.BaseValue);

        if (!clientChanged)
        {
            return new ThreeWayFieldResolution<T>(input.CurrentDatabaseValue, null);
        }

        if (!databaseChanged || comparer.Equals(input.IncomingValue, input.CurrentDatabaseValue))
        {
            return new ThreeWayFieldResolution<T>(input.IncomingValue, null);
        }

        var format = input.Formatter ?? (v => v?.ToString());
        var conflict = new FieldConflict(
            input.FieldName,
            format(input.BaseValue),
            format(input.IncomingValue),
            format(input.CurrentDatabaseValue));

        return new ThreeWayFieldResolution<T>(input.CurrentDatabaseValue, conflict);
    }
}
