using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TaskManager.Infrastructure;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.TestSupport;

public sealed class SqlServerTestDatabase : IDisposable
{
    private const string SolutionFileName       = "TaskManager.sln";
    private const string ApiProjectRelativePath = "src/TaskManager.Api";
    private const string SharedSettingsFileName = "appsettings.json";
    private const string LocalSettingsFileName  = "appsettings.Development.json";

    private readonly DbContextOptions<TaskManagerDbContext> _dbContextOptions;

    public SqlServerTestDatabase(string databaseNameSuffix)
    {
        ConnectionString  = ConnectionStringOfTheAppFor(databaseNameSuffix);
        _dbContextOptions = new DbContextOptionsBuilder<TaskManagerDbContext>().UseSqlServer(ConnectionString).Options;
        DeleteDatabase();
    }

    public string ConnectionString { get; }

    public TaskManagerDbContext CreateFreshDbContext() => new(_dbContextOptions);

    public void Dispose() => DeleteDatabase();

    private void DeleteDatabase()
    {
        using var dbContext = CreateFreshDbContext();
        dbContext.Database.EnsureDeleted();
    }

    private static string ConnectionStringOfTheAppFor(string databaseNameSuffix)
    {
        var appConnectionString = new ConfigurationBuilder()
            .SetBasePath(ApiProjectDirectory())
            .AddJsonFile(SharedSettingsFileName, optional: true)
            .AddJsonFile(LocalSettingsFileName, optional: true)
            .AddEnvironmentVariables()
            .Build()
            .GetConnectionString(InfrastructureServiceCollectionExtensions.ConnectionStringName);

        if (string.IsNullOrWhiteSpace(appConnectionString))
            throw new InvalidOperationException(
                $"The tests run on SQL Server and need the connection string '{InfrastructureServiceCollectionExtensions.ConnectionStringName}'. " +
                $"Copy appsettings.Development.example.json to {LocalSettingsFileName} in {ApiProjectRelativePath} and set your SQL Server instance.");

        var testConnectionString = new SqlConnectionStringBuilder(appConnectionString);
        testConnectionString.InitialCatalog = $"{testConnectionString.InitialCatalog}_{databaseNameSuffix}";
        return testConnectionString.ConnectionString;
    }

    private static string ApiProjectDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            directory = directory.Parent;

        return directory is null
            ? throw new InvalidOperationException($"{SolutionFileName} was not found above {AppContext.BaseDirectory}.")
            : Path.Combine(directory.FullName, ApiProjectRelativePath);
    }
}
