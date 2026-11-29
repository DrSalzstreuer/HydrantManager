using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Entities;

public sealed class MaintenanceRoute : AggregateRoot
{
    private readonly List<RouteAssignment> _assignments = [];
    private readonly List<RouteStop> _stops = [];

    private MaintenanceRoute()
    {
    }

    private MaintenanceRoute(
        Guid id,
        Guid maintenancePlanId,
        string name,
        DateOnly scheduledDate,
        string? notes,
        RouteStatus status) : base(id)
    {
        MaintenancePlanId = maintenancePlanId;
        Name = name;
        ScheduledDate = scheduledDate;
        Notes = notes;
        Status = status;
    }

    public Guid MaintenancePlanId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateOnly ScheduledDate { get; private set; }
    public RouteStatus Status { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<RouteAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyCollection<RouteStop> Stops => _stops.AsReadOnly();

    public static Result<MaintenanceRoute> Create(
        Guid maintenancePlanId,
        string name,
        DateOnly scheduledDate,
        string? notes = null)
    {
        if (maintenancePlanId == Guid.Empty)
        {
            return Result.Failure<MaintenanceRoute>(
                Error.Validation("MaintenanceRoute.InvalidPlan", "Maintenance plan ID must not be empty."));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<MaintenanceRoute>(
                Error.Validation("MaintenanceRoute.EmptyName", "Route name must not be empty."));
        }

        return Result.Success(new MaintenanceRoute(
            Guid.NewGuid(),
            maintenancePlanId,
            name.Trim(),
            scheduledDate,
            notes?.Trim(),
            RouteStatus.Planned));
    }

    public Result AssignUser(Guid userId, DateTimeOffset assignedAtUtc)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure(Error.Validation("RouteAssignment.InvalidUser", "User ID must not be empty."));
        }

        if (_assignments.Any(a => a.UserId == userId))
        {
            return Result.Success();
        }

        _assignments.Add(new RouteAssignment(Guid.NewGuid(), Id, userId, assignedAtUtc));
        if (Status == RouteStatus.Planned)
        {
            Status = RouteStatus.Assigned;
        }

        return Result.Success();
    }

    public void UnassignUser(Guid userId)
    {
        var existing = _assignments.FirstOrDefault(a => a.UserId == userId);
        if (existing is not null)
        {
            _assignments.Remove(existing);
            if (_assignments.Count == 0 && Status == RouteStatus.Assigned)
            {
                Status = RouteStatus.Planned;
            }
        }
    }

    public Result<RouteStop> AddStop(Guid hydrantId, int sortOrder)
    {
        if (hydrantId == Guid.Empty)
        {
            return Result.Failure<RouteStop>(
                Error.Validation("RouteStop.InvalidHydrant", "Hydrant ID must not be empty."));
        }

        if (_stops.Any(s => s.HydrantId == hydrantId))
        {
            return Result.Failure<RouteStop>(
                Error.Conflict("RouteStop.DuplicateHydrant", "Hydrant is already part of this route."));
        }

        var stop = new RouteStop(Guid.NewGuid(), Id, hydrantId, sortOrder);
        _stops.Add(stop);
        return Result.Success(stop);
    }

    public bool IsUserAssigned(Guid userId) => _assignments.Any(a => a.UserId == userId);

    public Result Start()
    {
        if (_stops.Count == 0)
        {
            return Result.Failure(Error.Validation("MaintenanceRoute.NoStops", "Cannot start a route without stops."));
        }

        Status = RouteStatus.InProgress;
        return Result.Success();
    }

    public Result Complete()
    {
        if (_stops.Any(s => s.Status is RouteStopStatus.Pending or RouteStopStatus.InProgress))
        {
            return Result.Failure(Error.Validation(
                "MaintenanceRoute.OpenStops",
                "All route stops must be completed or skipped before completing the route."));
        }

        Status = RouteStatus.Completed;
        return Result.Success();
    }
}
