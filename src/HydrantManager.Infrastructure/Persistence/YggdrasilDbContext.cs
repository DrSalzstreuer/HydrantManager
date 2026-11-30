using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Common.Models;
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

    public async Task<IReadOnlyList<TemporalSnapshot<TEntity>>> GetTemporalHistoryAsync<TEntity>(
        Guid entityId,
        CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        var rows = await Set<TEntity>()
            .TemporalAll()
            .AsNoTracking()
            .Where(e => e.Id == entityId)
            .OrderByDescending(e => EF.Property<DateTime>(e, "ValidFrom"))
            .ThenByDescending(e => EF.Property<DateTime>(e, "ValidTo"))
            .Select(e => new
            {
                Entity = e,
                ValidFrom = EF.Property<DateTime>(e, "ValidFrom"),
                ValidTo = EF.Property<DateTime>(e, "ValidTo")
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new TemporalSnapshot<TEntity>(
                row.Entity,
                DateTime.SpecifyKind(row.ValidFrom, DateTimeKind.Utc),
                DateTime.SpecifyKind(row.ValidTo, DateTimeKind.Utc)))
            .ToList();
    }

    public Task<TEntity?> GetTemporalAsOfAsync<TEntity>(
        Guid entityId,
        DateTime utcPointInTime,
        CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        var normalizedUtc = utcPointInTime.Kind switch
        {
            DateTimeKind.Utc => utcPointInTime,
            DateTimeKind.Local => utcPointInTime.ToUniversalTime(),
            _ => DateTime.SpecifyKind(utcPointInTime, DateTimeKind.Utc)
        };

        return Set<TEntity>()
            .TemporalAsOf(normalizedUtc)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entityId, cancellationToken);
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
