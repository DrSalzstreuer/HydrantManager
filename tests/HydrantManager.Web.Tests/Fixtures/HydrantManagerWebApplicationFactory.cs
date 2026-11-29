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
    private readonly string _databaseName = $"{ThrowawayPrefix}{Guid.NewGuid():N}"[..32];

    public string ConnectionString =>
        $"Server=(localdb)\\MSSQLLocalDB;Database={_databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("ConnectionStrings:IdentityConnection", ConnectionString);
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();

        var identityDb = scope.ServiceProvider.GetRequiredService<IdentityAppDbContext>();
        await identityDb.Database.MigrateAsync();

        var hydrantDb = scope.ServiceProvider.GetRequiredService<HydrantDbContext>();
        await hydrantDb.Database.MigrateAsync();

        await IdentitySeeder.SeedAsync(Services, seedDemoData: false);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();

        if (!_databaseName.StartsWith(ThrowawayPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to drop non-test database '{_databaseName}'.");
        }

        await using var connection = new SqlConnection(
            "Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True");
        await connection.OpenAsync();

        var escapedName = _databaseName.Replace("]", "]]", StringComparison.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(N'{_databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{escapedName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{escapedName}];
            END
            """;
        await command.ExecuteNonQueryAsync();
    }
}
