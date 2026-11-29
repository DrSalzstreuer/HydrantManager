namespace HydrantManager.Application.Common.Interfaces;

public interface IConcurrencyNotificationService
{
    Task NotifyHydrantUpdatedAsync(Guid hydrantId, string updatedBy, CancellationToken cancellationToken = default);
    Task NotifyRouteUpdatedAsync(Guid routeId, string updatedBy, CancellationToken cancellationToken = default);
}
