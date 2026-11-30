using HydrantManager.Domain.Entities;
using HydrantManager.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

public sealed class HydrantConfiguration : IEntityTypeConfiguration<Hydrant>
{
    public void Configure(EntityTypeBuilder<Hydrant> builder)
    {
        builder.ToTable(
            "Hydrants",
            DatabaseSchemas.Hydrants,
            tb => tb.ConfigureTemporalTable("Hydrants"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Number)
            .HasConversion(
                v => v.Value,
                v => HydrantNumber.Create(v).Value)
            .HasMaxLength(HydrantNumber.MaxLength)
            .IsRequired();

        builder.HasIndex(x => x.Number).IsUnique();

        builder.ComplexProperty(x => x.Location, loc =>
        {
            loc.Property(p => p.Latitude).HasColumnName("Latitude").HasPrecision(9, 6).IsRequired();
            loc.Property(p => p.Longitude).HasColumnName("Longitude").HasPrecision(9, 6).IsRequired();
        });

        builder.Property(x => x.Type).HasConversion<int>().IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.Street).HasMaxLength(200);
        builder.Property(x => x.LocationHint).HasMaxLength(300);
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.Ignore(x => x.DomainEvents);
    }
}
