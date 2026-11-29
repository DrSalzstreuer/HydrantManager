using HydrantManager.Application.Common.Interfaces;

namespace HydrantManager.Application.Tests;

internal sealed class TestDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
}
