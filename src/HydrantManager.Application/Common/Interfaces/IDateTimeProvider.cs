namespace HydrantManager.Application.Common.Interfaces;

public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
    DateOnly TodayUtc => DateOnly.FromDateTime(UtcNow.UtcDateTime);
}
