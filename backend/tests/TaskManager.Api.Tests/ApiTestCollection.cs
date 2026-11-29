namespace TaskManager.Api.Tests;

[CollectionDefinition(Name)]
public sealed class ApiTestCollection : ICollectionFixture<TaskManagerApiFactory>
{
    public const string Name = "Tests that share the API and its SQL Server test database";
}
