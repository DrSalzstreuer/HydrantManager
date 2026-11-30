using HydrantManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

public sealed class ChecklistTemplateItemConfiguration : IEntityTypeConfiguration<ChecklistTemplateItem>
{
    public void Configure(EntityTypeBuilder<ChecklistTemplateItem> builder)
    {
        builder.ToTable(
            "ChecklistTemplateItems",
            DatabaseSchemas.Maintenance,
            tb => tb.ConfigureTemporalTable("ChecklistTemplateItems"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.ExpectedRangeHint).HasMaxLength(200);
        builder.Property(x => x.ItemType).HasConversion<int>().IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Ignore(x => x.DomainEvents);
    }
}
