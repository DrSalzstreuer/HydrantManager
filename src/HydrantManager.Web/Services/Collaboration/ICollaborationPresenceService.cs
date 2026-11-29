using HydrantManager.Web.Hubs;

namespace HydrantManager.Web.Services.Collaboration;

public interface ICollaborationPresenceService
{
    event Action<string, IReadOnlyList<ActiveEditorInfo>>? ActiveEditorsChanged;
    event Action<ResourceUpdatedNotification>? ResourceUpdated;

    IReadOnlyList<ActiveEditorInfo> EnterResource(string connectionOrCircuitId, string resourceKey, string userName);
    void LeaveResource(string connectionOrCircuitId, string resourceKey);
    void LeaveAll(string connectionOrCircuitId);
    void BroadcastResourceUpdated(string resourceKey, string updatedBy);
}
