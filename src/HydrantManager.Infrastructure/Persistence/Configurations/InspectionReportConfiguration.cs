using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

public sealed class InspectionReportConfiguration : IEntityTypeConfiguration<InspectionReport>
{
    public void Configure(EntityTypeBuilder<InspectionReport> builder)
    {
        builder.ToTable(
            "InspectionReports",
            DatabaseSchemas.Inspections,
            tb => tb.ConfigureTemporalTable("InspectionReports"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.ResultingHydrantStatus).HasConversion<int?>();
        builder.Property(x => x.SummaryNotes).HasMaxLength(2000);
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Ignore(x => x.DomainEvents);

        builder.HasOne<Hydrant>()
            .WithMany()
            .HasForeignKey(x => x.HydrantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ChecklistTemplate>()
            .WithMany()
            .HasForeignKey(x => x.ChecklistTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Answers)
            .WithOne()
            .HasForeignKey(x => x.InspectionReportId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Photos)
            .WithOne()
            .HasForeignKey(x => x.InspectionReportId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Answers).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Photos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
