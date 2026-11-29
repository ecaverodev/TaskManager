namespace TaskManager.Infrastructure.Tests;

[CollectionDefinition(Name)]
public sealed class InfrastructureTestDatabaseCollection : ICollectionFixture<InfrastructureTestDatabase>
{
    public const string Name = "Tests that share the SQL Server test database";
}
