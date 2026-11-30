using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HydrantManager.Infrastructure.Persistence.Configurations;

/// <summary>
/// Hilfsmethoden zur einheitlichen Konfiguration von SQL-Server-Temporal-Tabellen im Schema <c>history</c>.
/// </summary>
internal static class TemporalTableConfigurationExtensions
{
    public static TableBuilder<TEntity> ConfigureTemporalTable<TEntity>(
        this TableBuilder<TEntity> tableBuilder,
        string historyTableName)
        where TEntity : class
    {
        return tableBuilder.IsTemporal(temporal =>
        {
            temporal.HasPeriodStart("ValidFrom");
            temporal.HasPeriodEnd("ValidTo");
            temporal.UseHistoryTable(historyTableName, DatabaseSchemas.History);
        });
    }
}
