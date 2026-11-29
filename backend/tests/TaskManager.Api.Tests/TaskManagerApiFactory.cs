using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskManager.Application.Dtos;
using TaskManager.Infrastructure;
using TaskManager.TestSupport;

namespace TaskManager.Api.Tests;

public sealed class TaskManagerApiFactory : WebApplicationFactory<Program>
{
    private const string DatabaseNameSuffix = "ApiTests";

    private readonly SqlServerTestDatabase _database = new(DatabaseNameSuffix);

    public static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:Key", "integration-test-signing-key-0123456789-abcdef");
        builder.UseSetting("Database:SeedDemoData", "true");
        builder.UseSetting($"ConnectionStrings:{InfrastructureServiceCollectionExtensions.ConnectionStringName}", _database.ConnectionString);
    }

    public async Task<(HttpClient Client, AuthResponse Auth)> CreateAuthenticatedClientAsync(string? email = null)
    {
        var client = CreateClient();
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(email ?? $"user-{Guid.NewGuid():N}@example.com", "Test User", "Passw0rd!"), ApiJsonOptions);
        registerResponse.EnsureSuccessStatusCode();

        var auth = (await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(ApiJsonOptions))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (client, auth);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _database.Dispose();
    }
}
