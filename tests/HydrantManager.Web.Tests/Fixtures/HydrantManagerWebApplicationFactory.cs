using HydrantManager.Infrastructure.Identity;
using HydrantManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HydrantManager.Web.Tests.Fixtures;

public sealed class HydrantManagerWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ThrowawayPrefix = "HydrantManager_Test_";
    private readonly string _runId = Guid.NewGuid().ToString("N")[..12];

    public string HeimdallDatabaseName => $"{ThrowawayPrefix}{_runId}_Heimdall";
    public string YggdrasilDatabaseName => $"{ThrowawayPrefix}{_runId}_Yggdrasil";
    public string MuninDatabaseName => $"{ThrowawayPrefix}{_runId}_Munin";
    public string HuginDatabaseName => $"{ThrowawayPrefix}{_runId}_Hugin";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:HeimdallConnection", BuildLocalDbConnection(HeimdallDatabaseName));
        builder.UseSetting("ConnectionStrings:YggdrasilConnection", BuildLocalDbConnection(YggdrasilDatabaseName));
        builder.UseSetting("ConnectionStrings:MuninConnection", BuildLocalDbConnection(MuninDatabaseName));
        builder.UseSetting("ConnectionStrings:HuginConnection", BuildLocalDbConnection(HuginDatabaseName));
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();

        var heimdallDb = scope.ServiceProvider.GetRequiredService<HeimdallDbContext>();
        await heimdallDb.Database.MigrateAsync();

        var yggdrasilDb = scope.ServiceProvider.GetRequiredService<YggdrasilDbContext>();
        await yggdrasilDb.Database.MigrateAsync();

        var muninDb = scope.ServiceProvider.GetRequiredService<MuninDbContext>();
        await muninDb.Database.MigrateAsync();

        var huginDb = scope.ServiceProvider.GetRequiredService<HuginDbContext>();
        await huginDb.Database.MigrateAsync();

        await IdentitySeeder.SeedAsync(Services, seedDemoData: false);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();

        await DropLocalDbDatabaseAsync(HeimdallDatabaseName);
        await DropLocalDbDatabaseAsync(YggdrasilDatabaseName);
        await DropLocalDbDatabaseAsync(MuninDatabaseName);
        await DropLocalDbDatabaseAsync(HuginDatabaseName);
    }

    private static string BuildLocalDbConnection(string databaseName) =>
        $"Server=(localdb)\\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    private static async Task DropLocalDbDatabaseAsync(string databaseName)
    {
        if (!databaseName.StartsWith(ThrowawayPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to drop non-test database '{databaseName}'.");
        }

        await using var connection = new SqlConnection(
            "Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True");
        await connection.OpenAsync();

        var escapedName = databaseName.Replace("]", "]]", StringComparison.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(N'{databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{escapedName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{escapedName}];
            END
            """;
        await command.ExecuteNonQueryAsync();
    }
}
