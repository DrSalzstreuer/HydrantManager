using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

public sealed class RouteStopConfiguration : IEntityTypeConfiguration<RouteStop>
{
    public void Configure(EntityTypeBuilder<RouteStop> builder)
    {
        builder.ToTable(
            "RouteStops",
            DatabaseSchemas.Maintenance,
            tb => tb.ConfigureTemporalTable("RouteStops"));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.MaintenanceRouteId, x.HydrantId }).IsUnique();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Hydrant>()
            .WithMany()
            .HasForeignKey(x => x.HydrantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
