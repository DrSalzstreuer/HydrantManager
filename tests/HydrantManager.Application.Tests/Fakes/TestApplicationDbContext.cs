using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Application.Tests;

internal sealed class TestApplicationDbContext(DbContextOptions<TestApplicationDbContext> options)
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
