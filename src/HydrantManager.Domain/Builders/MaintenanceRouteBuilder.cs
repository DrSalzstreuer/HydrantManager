using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;

namespace HydrantManager.Domain.Builders;

public sealed class MaintenanceRouteBuilder
{
    private Guid _maintenancePlanId;
    private string _name = string.Empty;
    private DateOnly _scheduledDate = DateOnly.FromDateTime(DateTime.Today);
    private string? _notes;
    private readonly List<Guid> _assignedUserIds = [];
    private readonly List<Guid> _hydrantIds = [];

    public static MaintenanceRouteBuilder Create() => new();

    public MaintenanceRouteBuilder ForPlan(Guid maintenancePlanId)
    {
        _maintenancePlanId = maintenancePlanId;
        return this;
    }

    public MaintenanceRouteBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public MaintenanceRouteBuilder ScheduledFor(DateOnly date)
    {
        _scheduledDate = date;
        return this;
    }

    public MaintenanceRouteBuilder WithNotes(string? notes)
    {
        _notes = notes;
        return this;
    }

    public MaintenanceRouteBuilder AssignUsers(params Guid[] userIds)
    {
        _assignedUserIds.AddRange(userIds);
        return this;
    }

    public MaintenanceRouteBuilder WithStops(params Guid[] hydrantIds)
    {
        _hydrantIds.AddRange(hydrantIds);
        return this;
    }

    public Result<MaintenanceRoute> Build(DateTimeOffset assignedAtUtc)
    {
        var routeResult = MaintenanceRoute.Create(_maintenancePlanId, _name, _scheduledDate, _notes);
        if (routeResult.IsFailure)
        {
            return routeResult;
        }

        var route = routeResult.Value;

        foreach (var userId in _assignedUserIds.Distinct())
        {
            var assignResult = route.AssignUser(userId, assignedAtUtc);
            if (assignResult.IsFailure)
            {
                return Result.Failure<MaintenanceRoute>(assignResult.Error);
            }
        }

        for (var i = 0; i < _hydrantIds.Count; i++)
        {
            var stopResult = route.AddStop(_hydrantIds[i], i + 1);
            if (stopResult.IsFailure)
            {
                return Result.Failure<MaintenanceRoute>(stopResult.Error);
            }
        }

        return Result.Success(route);
    }
}
