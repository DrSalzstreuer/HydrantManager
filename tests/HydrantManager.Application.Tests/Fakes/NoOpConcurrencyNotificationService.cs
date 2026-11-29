using HydrantManager.Application.Common.Interfaces;

namespace HydrantManager.Application.Tests;

internal sealed class NoOpConcurrencyNotificationService : IConcurrencyNotificationService
{
    public Task NotifyHydrantUpdatedAsync(Guid hydrantId, string updatedBy, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task NotifyRouteUpdatedAsync(Guid routeId, string updatedBy, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
