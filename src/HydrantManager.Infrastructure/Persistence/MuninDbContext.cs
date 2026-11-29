using HydrantManager.Infrastructure.Persistence.Munin;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Infrastructure.Persistence;

public sealed class MuninDbContext(
    DbContextOptions<MuninDbContext> options)
    : DbContext(options)
{
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DatabaseSchemas.Audit);
        builder.ApplyConfigurationsFromAssembly(
            typeof(MuninDbContext).Assembly,
            type => string.Equals(
                type.Namespace,
                "HydrantManager.Infrastructure.Persistence.Munin",
                StringComparison.Ordinal));
    }
}
