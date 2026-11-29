using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Infrastructure.Identity;
using HydrantManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Testcontainers.MsSql;
using Xunit;

namespace HydrantManager.Infrastructure.Tests.Fixtures;

public sealed class SqlServerTestDatabaseFixture : IAsyncLifetime
{
    private const string ThrowawayPrefix = "HydrantManager_Test_";
    private readonly string _databaseName = $"{ThrowawayPrefix}{Guid.NewGuid():N}"[..32];
    private MsSqlContainer? _container;
    private ServiceProvider? _identityServiceProvider;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Options.Create(new IdentityOptions
        {
            Stores = { SchemaVersion = IdentitySchemaVersions.Version3 }
        }));
        _identityServiceProvider = services.BuildServiceProvider();

        var useContainers = string.Equals(
            Environment.GetEnvironmentVariable("HYDRANTMANAGER_USE_TESTCONTAINERS"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        if (useContainers)
        {
            _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
            await _container.StartAsync();
            var builder = new SqlConnectionStringBuilder(_container.GetConnectionString())
            {
                InitialCatalog = _databaseName
            };
            ConnectionString = builder.ConnectionString;
        }
        else
        {
            ConnectionString =
                $"Server=(localdb)\\MSSQLLocalDB;Database={_databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
        }

        await using var identityContext = CreateIdentityDbContext();
        await identityContext.Database.MigrateAsync();

        await using var hydrantContext = CreateHydrantDbContext();
        await hydrantContext.Database.MigrateAsync();
    }

    public IdentityAppDbContext CreateIdentityDbContext()
    {
        var builder = new DbContextOptionsBuilder<IdentityAppDbContext>()
            .UseSqlServer(ConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(IdentityAppDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Identity);
            });

        if (_identityServiceProvider is not null)
        {
            builder.UseApplicationServiceProvider(_identityServiceProvider);
        }

        return new IdentityAppDbContext(builder.Options);
    }

    public HydrantDbContext CreateHydrantDbContext(string actorName = "integration-test")
    {
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserName.Returns(actorName);

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(_ => DateTimeOffset.UtcNow);
        dateTimeProvider.TodayUtc.Returns(_ => DateOnly.FromDateTime(DateTime.UtcNow));

        var options = new DbContextOptionsBuilder<HydrantDbContext>()
            .UseSqlServer(ConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(HydrantDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Hydrants);
            })
            .Options;

        return new HydrantDbContext(options, currentUser, dateTimeProvider);
    }

    public async Task DisposeAsync()
    {
        if (_identityServiceProvider is not null)
        {
            await _identityServiceProvider.DisposeAsync();
        }

        if (_container is not null)
        {
            await _container.DisposeAsync();
            return;
        }

        if (!_databaseName.StartsWith(ThrowawayPrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to drop non-test database '{_databaseName}'.");
        }

        await DropLocalDbDatabaseAsync(_databaseName);
    }

    private static async Task DropLocalDbDatabaseAsync(string databaseName)
    {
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
