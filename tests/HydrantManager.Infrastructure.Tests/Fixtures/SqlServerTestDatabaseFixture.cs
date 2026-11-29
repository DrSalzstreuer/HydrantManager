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
    private readonly string _runId = Guid.NewGuid().ToString("N")[..12];
    private MsSqlContainer? _container;
    private ServiceProvider? _identityServiceProvider;

    public string HeimdallDatabaseName => $"{ThrowawayPrefix}{_runId}_Heimdall";
    public string YggdrasilDatabaseName => $"{ThrowawayPrefix}{_runId}_Yggdrasil";
    public string MuninDatabaseName => $"{ThrowawayPrefix}{_runId}_Munin";
    public string HuginDatabaseName => $"{ThrowawayPrefix}{_runId}_Hugin";

    public string HeimdallConnectionString { get; private set; } = string.Empty;
    public string YggdrasilConnectionString { get; private set; } = string.Empty;
    public string MuninConnectionString { get; private set; } = string.Empty;
    public string HuginConnectionString { get; private set; } = string.Empty;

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
            var baseConnection = _container.GetConnectionString();
            HeimdallConnectionString = BuildConnection(baseConnection, HeimdallDatabaseName);
            YggdrasilConnectionString = BuildConnection(baseConnection, YggdrasilDatabaseName);
            MuninConnectionString = BuildConnection(baseConnection, MuninDatabaseName);
            HuginConnectionString = BuildConnection(baseConnection, HuginDatabaseName);
        }
        else
        {
            HeimdallConnectionString = BuildLocalDbConnection(HeimdallDatabaseName);
            YggdrasilConnectionString = BuildLocalDbConnection(YggdrasilDatabaseName);
            MuninConnectionString = BuildLocalDbConnection(MuninDatabaseName);
            HuginConnectionString = BuildLocalDbConnection(HuginDatabaseName);
        }

        await using var heimdall = CreateHeimdallDbContext();
        await heimdall.Database.MigrateAsync();

        await using var yggdrasil = CreateYggdrasilDbContext();
        await yggdrasil.Database.MigrateAsync();

        await using var munin = CreateMuninDbContext();
        await munin.Database.MigrateAsync();

        await using var hugin = CreateHuginDbContext();
        await hugin.Database.MigrateAsync();
    }

    public HeimdallDbContext CreateHeimdallDbContext()
    {
        var builder = new DbContextOptionsBuilder<HeimdallDbContext>()
            .UseSqlServer(HeimdallConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(HeimdallDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Identity);
            });

        if (_identityServiceProvider is not null)
        {
            builder.UseApplicationServiceProvider(_identityServiceProvider);
        }

        return new HeimdallDbContext(builder.Options);
    }

    public YggdrasilDbContext CreateYggdrasilDbContext(string actorName = "integration-test")
    {
        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserName.Returns(actorName);

        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(_ => DateTimeOffset.UtcNow);
        dateTimeProvider.TodayUtc.Returns(_ => DateOnly.FromDateTime(DateTime.UtcNow));

        var options = new DbContextOptionsBuilder<YggdrasilDbContext>()
            .UseSqlServer(YggdrasilConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(YggdrasilDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Hydrants);
            })
            .Options;

        return new YggdrasilDbContext(options, currentUser, dateTimeProvider);
    }

    public MuninDbContext CreateMuninDbContext()
    {
        var options = new DbContextOptionsBuilder<MuninDbContext>()
            .UseSqlServer(MuninConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(MuninDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Audit);
            })
            .Options;

        return new MuninDbContext(options);
    }

    public HuginDbContext CreateHuginDbContext()
    {
        var options = new DbContextOptionsBuilder<HuginDbContext>()
            .UseSqlServer(HuginConnectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(HuginDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable("__EFMigrationsHistory", DatabaseSchemas.Jobs);
            })
            .Options;

        return new HuginDbContext(options);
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

        await DropLocalDbDatabaseAsync(HeimdallDatabaseName);
        await DropLocalDbDatabaseAsync(YggdrasilDatabaseName);
        await DropLocalDbDatabaseAsync(MuninDatabaseName);
        await DropLocalDbDatabaseAsync(HuginDatabaseName);
    }

    private static string BuildLocalDbConnection(string databaseName) =>
        $"Server=(localdb)\\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    private static string BuildConnection(string baseConnectionString, string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(baseConnectionString)
        {
            InitialCatalog = databaseName
        };
        return builder.ConnectionString;
    }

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
