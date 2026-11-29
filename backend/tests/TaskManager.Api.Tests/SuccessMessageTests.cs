using System.Net;
using System.Net.Http.Json;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;
using static TaskManager.Api.Tests.TaskManagerApiFactory;

namespace TaskManager.Api.Tests;

[Collection(ApiTestCollection.Name)]
public class SuccessMessageTests(TaskManagerApiFactory apiFactory)
{
    private const string SuccessMessageHeaderName = "X-Message";

    private static string? ReadSuccessMessage(HttpResponseMessage response)
        => response.Headers.TryGetValues(SuccessMessageHeaderName, out var headerValues)
            ? Uri.UnescapeDataString(headerValues.Single())
            : null;

    private static HttpRequestMessage CreatePostRequest(string url, object body, string? acceptLanguage = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body, options: ApiJsonOptions) };
        if (acceptLanguage is not null)
            request.Headers.AcceptLanguage.ParseAdd(acceptLanguage);
        return request;
    }

    [Fact]
    public async Task Create_ReturnsEnglishMessage_ByDefault()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var response = await client.SendAsync(CreatePostRequest("/api/tasks", new CreateTaskRequest("A", null, null)));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        ReadSuccessMessage(response).Should().Be("Task created.");
    }

    [Fact]
    public async Task Create_ReturnsSpanishMessage_WhenAskedInSpanish()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var response = await client.SendAsync(CreatePostRequest("/api/tasks", new CreateTaskRequest("A", null, null), "es"));

        ReadSuccessMessage(response).Should().Be("Tarea creada.");
    }

    [Fact]
    public async Task UpdateAndDelete_ReturnTheirOwnMessages_AndDeleteStays204()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var createdTask = await client.CreateTaskAsync("A");

        var updateResponse = await client.PutAsJsonAsync($"/api/tasks/{createdTask.Id}", new UpdateTaskRequest("A", null, null), ApiJsonOptions);
        var deleteResponse = await client.DeleteAsync($"/api/tasks/{createdTask.Id}");

        ReadSuccessMessage(updateResponse).Should().Be("Changes saved.");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        ReadSuccessMessage(deleteResponse).Should().Be("Task deleted.");
    }

    [Fact]
    public async Task EachWorkflowStep_HasItsOwnMessage_InSpanish_AndReopeningFromDoneIsNotAStart()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var task        = await client.CreateTaskAsync("A");

        HttpRequestMessage SpanishStatusChangeTo(TaskItemStatus targetStatus)
            => CreatePostRequest($"/api/tasks/{task.Id}/status", new ChangeTaskStatusRequest(targetStatus), "es");

        ReadSuccessMessage(await client.SendAsync(SpanishStatusChangeTo(TaskItemStatus.InProgress))).Should().Be("Tarea iniciada.");
        ReadSuccessMessage(await client.SendAsync(SpanishStatusChangeTo(TaskItemStatus.Done))).Should().Be("Tarea marcada como hecha.");
        ReadSuccessMessage(await client.SendAsync(SpanishStatusChangeTo(TaskItemStatus.InProgress))).Should().Be("Tarea reabierta.");
    }

    [Fact]
    public async Task IllegalWorkflowStep_HasNoSuccessMessage()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var task        = await client.CreateTaskAsync("A");

        var response = await client.SendAsync(CreatePostRequest($"/api/tasks/{task.Id}/status", new ChangeTaskStatusRequest(TaskItemStatus.Done)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ReadSuccessMessage(response).Should().BeNull();
    }

    [Fact]
    public async Task FailedRequest_HasNoSuccessMessage()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var response = await client.SendAsync(CreatePostRequest("/api/tasks", new CreateTaskRequest("", null, null)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ReadSuccessMessage(response).Should().BeNull();
    }

    [Fact]
    public async Task Register_ReturnsWelcomeMessage_InSpanish()
    {
        var client = apiFactory.CreateClient();

        var response = await client.SendAsync(CreatePostRequest("/api/auth/register",
            new RegisterRequest($"user-{Guid.NewGuid():N}@example.com", "Test User", "Passw0rd!"), "es-ES"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        ReadSuccessMessage(response).Should().Be("Cuenta creada. ¡Bienvenido!");
    }

    [Fact]
    public async Task Message_IsExposedToTheBrowser_ThroughCors()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var request     = CreatePostRequest("/api/tasks", new CreateTaskRequest("A", null, null));
        request.Headers.Add("Origin", "http://localhost:4200");

        var response = await client.SendAsync(request);

        response.Headers.GetValues("Access-Control-Expose-Headers")
            .Should().Contain(exposedHeaders => exposedHeaders.Contains(SuccessMessageHeaderName));
    }
}
