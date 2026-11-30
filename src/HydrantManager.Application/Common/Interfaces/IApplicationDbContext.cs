using HydrantManager.Application.Common.Models;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Hydrant> Hydrants { get; }
    DbSet<ChecklistTemplate> ChecklistTemplates { get; }
    DbSet<ChecklistTemplateItem> ChecklistTemplateItems { get; }
    DbSet<MaintenancePlan> MaintenancePlans { get; }
    DbSet<MaintenanceRoute> MaintenanceRoutes { get; }
    DbSet<RouteAssignment> RouteAssignments { get; }
    DbSet<RouteStop> RouteStops { get; }
    DbSet<InspectionReport> InspectionReports { get; }
    DbSet<InspectionAnswer> InspectionAnswers { get; }
    DbSet<InspectionPhoto> InspectionPhotos { get; }

    Task<IReadOnlyList<TemporalSnapshot<TEntity>>> GetTemporalHistoryAsync<TEntity>(
        Guid entityId,
        CancellationToken cancellationToken = default)
        where TEntity : Entity;

    Task<TEntity?> GetTemporalAsOfAsync<TEntity>(
        Guid entityId,
        DateTime utcPointInTime,
        CancellationToken cancellationToken = default)
        where TEntity : Entity;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
