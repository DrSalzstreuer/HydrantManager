using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Common.Models;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Tests;

internal sealed class TestApplicationDbContext(DbContextOptions<TestApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    private readonly Dictionary<(Type EntityType, Guid EntityId), List<object>> _temporalSnapshots = [];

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

    public void SeedTemporalHistory<TEntity>(
        Guid entityId,
        params TemporalSnapshot<TEntity>[] snapshots)
        where TEntity : Entity
    {
        _temporalSnapshots[(typeof(TEntity), entityId)] = [.. snapshots];
    }

    public async Task<IReadOnlyList<TemporalSnapshot<TEntity>>> GetTemporalHistoryAsync<TEntity>(
        Guid entityId,
        CancellationToken cancellationToken = default)
        where TEntity : Entity
    {
        if (_temporalSnapshots.TryGetValue((typeof(TEntity), entityId), out var rawSnapshots))
        {
            return rawSnapshots
                .Cast<TemporalSnapshot<TEntity>>()
                .OrderByDescending(s => s.ValidFromUtc)
                .ThenByDescending(s => s.ValidToUtc)
                .ToList();
        }

        var current = await Set<TEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entityId, cancellationToken);

        if (current is null)
        {
            return [];
        }

        var validFromUtc = current.CreatedAtUtc.UtcDateTime;
        var validToUtc = new DateTime(9999, 12, 31, 23, 59, 59, 999, DateTimeKind.Utc);
        return [new TemporalSnapshot<TEntity>(current, validFromUtc, validToUtc)];
    }

    public async Task<TEntity?> GetTemporalAsOfAsync<TEntity>(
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

        if (_temporalSnapshots.TryGetValue((typeof(TEntity), entityId), out var rawSnapshots))
        {
            return rawSnapshots
                .Cast<TemporalSnapshot<TEntity>>()
                .Where(s => s.ValidFromUtc <= normalizedUtc && normalizedUtc < s.ValidToUtc)
                .OrderByDescending(s => s.ValidFromUtc)
                .ThenByDescending(s => s.ValidToUtc)
                .Select(s => s.Entity)
                .FirstOrDefault();
        }

        return await Set<TEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == entityId, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Hydrant>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Number)
                .HasConversion(v => v.Value, v => HydrantNumber.Create(v).Value);
            builder.OwnsOne(x => x.Location, loc =>
            {
                loc.Property(p => p.Latitude);
                loc.Property(p => p.Longitude);
            });
            builder.Ignore(x => x.DomainEvents);
        });

        modelBuilder.Entity<ChecklistTemplate>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<ChecklistTemplateItem>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<MaintenancePlan>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<MaintenanceRoute>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<RouteAssignment>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<RouteStop>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<InspectionReport>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<InspectionAnswer>().Ignore(x => x.DomainEvents);
        modelBuilder.Entity<InspectionPhoto>().Ignore(x => x.DomainEvents);
    }
}
