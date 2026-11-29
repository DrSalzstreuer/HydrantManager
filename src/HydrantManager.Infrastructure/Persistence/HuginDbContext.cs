using HydrantManager.Infrastructure.Persistence.Hugin;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Infrastructure.Persistence;

public sealed class HuginDbContext(
    DbContextOptions<HuginDbContext> options)
    : DbContext(options)
{
    public DbSet<EmailOutboxMessage> EmailOutboxMessages => Set<EmailOutboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DatabaseSchemas.Jobs);
        builder.ApplyConfigurationsFromAssembly(
            typeof(HuginDbContext).Assembly,
            type => string.Equals(
                type.Namespace,
                "HydrantManager.Infrastructure.Persistence.Hugin",
                StringComparison.Ordinal));
    }
}
