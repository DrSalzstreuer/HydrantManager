using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HydrantManager.Web.Hubs;

[Authorize]
public sealed class CollaborationHub : Hub
{
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, ActiveEditorInfo>> ActiveEditorsByResource =
        new(StringComparer.Ordinal);

    private static readonly ConcurrentDictionary<string, string> ResourceByConnection =
        new(StringComparer.Ordinal);

    public async Task EnterResource(string resourceKey)
    {
        if (string.IsNullOrWhiteSpace(resourceKey))
        {
            return;
        }

        await LeaveCurrentResourceInternalAsync();

        var userName = Context.User?.Identity?.Name ?? "Unbekannt";
        var editors = ActiveEditorsByResource.GetOrAdd(
            resourceKey,
            _ => new ConcurrentDictionary<string, ActiveEditorInfo>(StringComparer.Ordinal));

        editors[Context.ConnectionId] = new ActiveEditorInfo(userName, DateTimeOffset.UtcNow);
        ResourceByConnection[Context.ConnectionId] = resourceKey;

        await Groups.AddToGroupAsync(Context.ConnectionId, resourceKey);
        await BroadcastEditorsAsync(resourceKey, editors);
    }

    public async Task LeaveResource(string resourceKey)
    {
        if (string.IsNullOrWhiteSpace(resourceKey))
        {
            return;
        }

        await LeaveResourceInternalAsync(resourceKey);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveCurrentResourceInternalAsync();
        await base.OnDisconnectedAsync(exception);
    }

    private async Task LeaveCurrentResourceInternalAsync()
    {
        if (ResourceByConnection.TryRemove(Context.ConnectionId, out var existingKey))
        {
            await LeaveResourceInternalAsync(existingKey);
        }
    }

    private async Task LeaveResourceInternalAsync(string resourceKey)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, resourceKey);

        if (ActiveEditorsByResource.TryGetValue(resourceKey, out var editors))
        {
            editors.TryRemove(Context.ConnectionId, out _);
            await BroadcastEditorsAsync(resourceKey, editors);

            if (editors.IsEmpty)
            {
                ActiveEditorsByResource.TryRemove(resourceKey, out _);
            }
        }
    }

    private Task BroadcastEditorsAsync(
        string resourceKey,
        ConcurrentDictionary<string, ActiveEditorInfo> editors)
    {
        var distinctUsers = editors.Values
            .GroupBy(e => e.UserName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderBy(x => x.StartedAtUtc).First())
            .ToList();

        return Clients.Group(resourceKey).SendAsync("ActiveEditorsChanged", resourceKey, distinctUsers);
    }
}
