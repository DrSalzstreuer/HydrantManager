using System.Collections.Concurrent;
using HydrantManager.Web.Hubs;

namespace HydrantManager.Web.Services.Collaboration;

public sealed class CollaborationPresenceService : ICollaborationPresenceService
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, ActiveEditorInfo>> _editorsByResource =
        new(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, string> _resourceByClient =
        new(StringComparer.Ordinal);

    public event Action<string, IReadOnlyList<ActiveEditorInfo>>? ActiveEditorsChanged;
    public event Action<ResourceUpdatedNotification>? ResourceUpdated;

    public IReadOnlyList<ActiveEditorInfo> EnterResource(string connectionOrCircuitId, string resourceKey, string userName)
    {
        if (string.IsNullOrWhiteSpace(resourceKey))
        {
            return [];
        }

        LeaveAll(connectionOrCircuitId);

        var editors = _editorsByResource.GetOrAdd(
            resourceKey,
            _ => new ConcurrentDictionary<string, ActiveEditorInfo>(StringComparer.Ordinal));

        editors[connectionOrCircuitId] = new ActiveEditorInfo(userName, DateTimeOffset.UtcNow);
        _resourceByClient[connectionOrCircuitId] = resourceKey;

        var snapshot = GetDistinctSnapshot(editors);
        ActiveEditorsChanged?.Invoke(resourceKey, snapshot);
        return snapshot;
    }

    public void LeaveResource(string connectionOrCircuitId, string resourceKey)
    {
        if (_editorsByResource.TryGetValue(resourceKey, out var editors))
        {
            editors.TryRemove(connectionOrCircuitId, out _);
            ActiveEditorsChanged?.Invoke(resourceKey, GetDistinctSnapshot(editors));

            if (editors.IsEmpty)
            {
                _editorsByResource.TryRemove(resourceKey, out _);
            }
        }
    }

    public void LeaveAll(string connectionOrCircuitId)
    {
        if (_resourceByClient.TryRemove(connectionOrCircuitId, out var existingKey))
        {
            LeaveResource(connectionOrCircuitId, existingKey);
        }
    }

    public void BroadcastResourceUpdated(string resourceKey, string updatedBy) =>
        ResourceUpdated?.Invoke(new ResourceUpdatedNotification(resourceKey, updatedBy));

    private static List<ActiveEditorInfo> GetDistinctSnapshot(ConcurrentDictionary<string, ActiveEditorInfo> editors) =>
        editors.Values
            .GroupBy(e => e.UserName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderBy(x => x.StartedAtUtc).First())
            .ToList();
}
