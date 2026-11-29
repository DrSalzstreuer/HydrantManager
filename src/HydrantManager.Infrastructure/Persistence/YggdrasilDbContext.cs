using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Infrastructure.Persistence;

public sealed class YggdrasilDbContext(
    DbContextOptions<YggdrasilDbContext> options,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Hydrant> Hydrants => Set<Hydrant>();
    public DbSet<ChecklistTemplate> ChecklistTemplates => Set<ChecklistTemplate>();
    public DbSet<ChecklistTemplateItem> ChecklistTemplateItems => Set<ChecklistTemplateItem>();
    public DbSet<MaintenancePlan> MaintenancePlans => Set<MaintenancePlan>();
    public DbSet<MaintenanceRoute> MaintenanceRoutes => Set<MaintenanceRoute>();
    public DbSet<RouteAssignment> RouteAssignments => Set<RouteAssignment>();
    public DbSet<RouteStop> RouteStops => Set<RouteStop>();
    public DbSet<InspectionReport> InspectionReports => Set<InspectionReport>();
    public DbSet<InspectionAnswer> InspectionAnswers => Set<InspectionAnswer>();
    public DbSet<InspectionPhoto> InspectionPhotos => Set<InspectionPhoto>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DatabaseSchemas.Hydrants);
        builder.ApplyConfigurationsFromAssembly(
            typeof(YggdrasilDbContext).Assembly,
            type => string.Equals(
                type.Namespace,
                "HydrantManager.Infrastructure.Persistence.Configurations",
                StringComparison.Ordinal));
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = dateTimeProvider.UtcNow;
        var actor = currentUserService.UserName ?? currentUserService.UserId?.ToString() ?? "system";

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.SetCreatedAudit(utcNow, actor);
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.SetUpdatedAudit(utcNow, actor);
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
