using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

public sealed class MaintenanceRouteConfiguration : IEntityTypeConfiguration<MaintenanceRoute>
{
    public void Configure(EntityTypeBuilder<MaintenanceRoute> builder)
    {
        builder.ToTable(
            "MaintenanceRoutes",
            DatabaseSchemas.Maintenance,
            tb => tb.ConfigureTemporalTable("MaintenanceRoutes"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<MaintenancePlan>()
            .WithMany()
            .HasForeignKey(x => x.MaintenancePlanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Assignments)
            .WithOne()
            .HasForeignKey(x => x.MaintenanceRouteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Stops)
            .WithOne()
            .HasForeignKey(x => x.MaintenanceRouteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Stops).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
