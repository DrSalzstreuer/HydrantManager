using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Entities;

public sealed class RouteStop : Entity
{
    private RouteStop()
    {
    }

    internal RouteStop(Guid id, Guid maintenanceRouteId, Guid hydrantId, int sortOrder)
        : base(id)
    {
        MaintenanceRouteId = maintenanceRouteId;
        HydrantId = hydrantId;
        SortOrder = sortOrder;
        Status = RouteStopStatus.Pending;
    }

    public Guid MaintenanceRouteId { get; private set; }
    public Guid HydrantId { get; private set; }
    public int SortOrder { get; private set; }
    public RouteStopStatus Status { get; private set; }

    public void MarkCompleted() => Status = RouteStopStatus.Completed;
    public void MarkInProgress() => Status = RouteStopStatus.InProgress;
    public void MarkSkipped() => Status = RouteStopStatus.Skipped;
}
