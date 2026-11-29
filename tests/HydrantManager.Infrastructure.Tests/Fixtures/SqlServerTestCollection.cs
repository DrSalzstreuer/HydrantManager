using Xunit;

namespace HydrantManager.Infrastructure.Tests.Fixtures;

[CollectionDefinition(CollectionName)]
public sealed class SqlServerTestCollection : ICollectionFixture<SqlServerTestDatabaseFixture>
{
    public const string CollectionName = "SqlServerIntegration";
}
