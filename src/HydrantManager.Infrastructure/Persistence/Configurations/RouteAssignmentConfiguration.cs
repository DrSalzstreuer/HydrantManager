using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

public sealed class RouteAssignmentConfiguration : IEntityTypeConfiguration<RouteAssignment>
{
    public void Configure(EntityTypeBuilder<RouteAssignment> builder)
    {
        builder.ToTable(
            "RouteAssignments",
            DatabaseSchemas.Maintenance,
            tb => tb.ConfigureTemporalTable("RouteAssignments"));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.MaintenanceRouteId, x.UserId }).IsUnique();
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Ignore(x => x.DomainEvents);
    }
}
