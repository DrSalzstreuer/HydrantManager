using HydrantManager.Domain.Common;

namespace HydrantManager.Domain.Entities;

public sealed class RouteAssignment : Entity
{
    private RouteAssignment()
    {
    }

    internal RouteAssignment(Guid id, Guid maintenanceRouteId, Guid userId, DateTimeOffset assignedAtUtc)
        : base(id)
    {
        MaintenanceRouteId = maintenanceRouteId;
        UserId = userId;
        AssignedAtUtc = assignedAtUtc;
    }

    public Guid MaintenanceRouteId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }
}
