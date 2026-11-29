using System.Net.Http.Json;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;
using static TaskManager.Api.Tests.TaskManagerApiFactory;

namespace TaskManager.Api.Tests;

internal static class TaskClientExtensions
{
    public static async Task<TaskDto> CreateTaskAsync(this HttpClient client, string title, DateOnly? dueDate = null, DateOnly? startDate = null)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(title, null, dueDate, startDate), ApiJsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(ApiJsonOptions))!;
    }

    public static async Task<TaskDto> ChangeStatusAsync(this HttpClient client, Guid taskId, TaskItemStatus targetStatus)
    {
        var response = await client.PostAsJsonAsync($"/api/tasks/{taskId}/status", new ChangeTaskStatusRequest(targetStatus), ApiJsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(ApiJsonOptions))!;
    }
}
