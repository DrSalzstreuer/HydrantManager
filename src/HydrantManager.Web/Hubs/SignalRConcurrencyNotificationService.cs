using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Web.Services.Collaboration;
using Microsoft.AspNetCore.SignalR;

namespace HydrantManager.Web.Hubs;

public sealed class SignalRConcurrencyNotificationService(
    IHubContext<CollaborationHub> hubContext,
    ICollaborationPresenceService presenceService)
    : IConcurrencyNotificationService
{
    public Task NotifyHydrantUpdatedAsync(Guid hydrantId, string updatedBy, CancellationToken cancellationToken = default)
    {
        var resourceKey = $"hydrant:{hydrantId}";
        presenceService.BroadcastResourceUpdated(resourceKey, updatedBy);
        return hubContext.Clients.Group(resourceKey).SendAsync(
            "ResourceUpdated",
            new ResourceUpdatedNotification(resourceKey, updatedBy),
            cancellationToken);
    }

    public Task NotifyRouteUpdatedAsync(Guid routeId, string updatedBy, CancellationToken cancellationToken = default)
    {
        var resourceKey = $"route:{routeId}";
        presenceService.BroadcastResourceUpdated(resourceKey, updatedBy);
        return hubContext.Clients.Group(resourceKey).SendAsync(
            "ResourceUpdated",
            new ResourceUpdatedNotification(resourceKey, updatedBy),
            cancellationToken);
    }
}
