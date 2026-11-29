using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;
using static TaskManager.Api.Tests.TaskManagerApiFactory;

namespace TaskManager.Api.Tests;

[Collection(ApiTestCollection.Name)]
public class TaskEndpointsTests(TaskManagerApiFactory apiFactory)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Tasks_WithoutToken_Return401()
    {
        var response = await apiFactory.CreateClient().GetAsync("/api/tasks");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task FullFlow_CreateReadUpdateCompleteListAndDelete()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var createResponse = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Write README", "Setup + architecture", Today.AddDays(2)), ApiJsonOptions);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        createResponse.Headers.Location.Should().NotBeNull();
        var createdTask = (await createResponse.Content.ReadFromJsonAsync<TaskDto>(ApiJsonOptions))!;
        createdTask.Status.Should().Be(TaskItemStatus.Todo);

        var fetchedTask = await client.GetFromJsonAsync<TaskDto>($"/api/tasks/{createdTask.Id}", ApiJsonOptions);
        fetchedTask!.Title.Should().Be("Write README");

        var updateResponse = await client.PutAsJsonAsync($"/api/tasks/{createdTask.Id}",
            new UpdateTaskRequest("Write README.md", null, createdTask.DueDate), ApiJsonOptions);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedTask = (await updateResponse.Content.ReadFromJsonAsync<TaskDto>(ApiJsonOptions))!;
        updatedTask.Title.Should().Be("Write README.md");

        await client.ChangeStatusAsync(createdTask.Id, TaskItemStatus.InProgress);
        (await client.ChangeStatusAsync(createdTask.Id, TaskItemStatus.Done)).Status.Should().Be(TaskItemStatus.Done);

        var doneTasks = await client.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks?status=Done", ApiJsonOptions);
        doneTasks!.Items.Should().ContainSingle(task => task.Id == createdTask.Id);

        (await client.DeleteAsync($"/api/tasks/{createdTask.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetAsync($"/api/tasks/{createdTask.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task NewUser_StartsWithEmptyList()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var taskPage    = await client.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks", ApiJsonOptions);
        taskPage!.Items.Should().BeEmpty();
        taskPage.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task List_IsPagedOnTheServer()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        for (var taskNumber = 1; taskNumber <= 12; taskNumber++)
            await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest($"Task {taskNumber:00}", null, Today.AddDays(taskNumber)), ApiJsonOptions);

        var secondPage = await client.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks?page=2&pageSize=5", ApiJsonOptions);

        secondPage!.Items.Select(task => task.Title).Should().Equal("Task 06", "Task 07", "Task 08", "Task 09", "Task 10");
        secondPage.Page.Should().Be(2);
        secondPage.PageSize.Should().Be(5);
        secondPage.TotalCount.Should().Be(12);
        secondPage.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task Options_PublishPagingConfigFromAppSettings_AndEnumNamesExactlyAsAccepted()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var optionsJson = await client.GetStringAsync("/api/tasks/options");
        var listOptions = JsonSerializer.Deserialize<TaskListOptionsDto>(optionsJson, ApiJsonOptions);

        listOptions!.PageSizes.Should().Equal(5, 10, 20, 50);
        listOptions.DefaultPageSize.Should().Be(10);
        listOptions.MaxPageSize.Should().Be(100);
        optionsJson.Should().Contain("\"InProgress\"").And.Contain("\"Overdue\"");
    }

    [Fact]
    public async Task List_WithoutPageSize_UsesConfiguredDefault()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        (await client.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks", ApiJsonOptions))!.PageSize.Should().Be(10);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task List_WithInvalidPaging_Returns400(string pagingQuery)
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        (await client.GetAsync($"/api/tasks?{pagingQuery}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Summary_ReturnsCounts_AndFocusNarrowsThem()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        await client.CreateTaskAsync("A");
        var taskToComplete = await client.CreateTaskAsync("B");
        await client.ChangeStatusAsync(taskToComplete.Id, TaskItemStatus.InProgress);
        await client.ChangeStatusAsync(taskToComplete.Id, TaskItemStatus.Done);

        var allTasksSummary  = await client.GetFromJsonAsync<TaskSummaryDto>("/api/tasks/summary", ApiJsonOptions);
        var openTasksSummary = await client.GetFromJsonAsync<TaskSummaryDto>("/api/tasks/summary?focus=Open", ApiJsonOptions);

        allTasksSummary.Should().Be(new TaskSummaryDto(All: 2, Todo: 1, InProgress: 0, Done: 1, Overdue: 0));
        openTasksSummary.Should().Be(new TaskSummaryDto(All: 1, Todo: 1, InProgress: 0, Done: 0, Overdue: 0));
    }

    [Fact]
    public async Task Search_NarrowsTheListAndTheSummary_ByTitleOrDescription()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        await client.CreateTaskAsync("Quarterly report");
        await client.CreateTaskAsync("Buy milk");
        await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Call the bank", "About the yearly REPORT", null), ApiJsonOptions);

        var matchingTasks   = await client.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks?search=%20report%20", ApiJsonOptions);
        var matchingSummary = await client.GetFromJsonAsync<TaskSummaryDto>("/api/tasks/summary?search=report", ApiJsonOptions);

        matchingTasks!.Items.Select(task => task.Title).Should().BeEquivalentTo("Quarterly report", "Call the bank");
        matchingTasks.TotalCount.Should().Be(2);
        matchingSummary.Should().Be(new TaskSummaryDto(All: 2, Todo: 2, InProgress: 0, Done: 0, Overdue: 0));
    }

    [Theory]
    [InlineData("/api/tasks")]
    [InlineData("/api/tasks/summary")]
    public async Task Search_WithTextOverTheLimit_Returns400OnTheSearchField(string endpoint)
    {
        var (client, _)            = await apiFactory.CreateAuthenticatedClientAsync();
        var searchTextOverTheLimit = new string('x', 101);

        var response = await client.GetAsync($"{endpoint}?search={searchTextOverTheLimit}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("\"search\"").And.Contain("Search text cannot exceed 100 characters.");
    }

    [Fact]
    public async Task User_CannotReadUpdateOrDelete_AnotherUsersTask_AndTheOwnersTaskIsUntouched()
    {
        var (alice, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var (bob, _)   = await apiFactory.CreateAuthenticatedClientAsync();

        var alicesTask = await alice.CreateTaskAsync("Alice only");
        var alicesTaskUrl = $"/api/tasks/{alicesTask.Id}";

        (await bob.GetAsync(alicesTaskUrl)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.PostAsJsonAsync($"{alicesTaskUrl}/status", new ChangeTaskStatusRequest(TaskItemStatus.InProgress), ApiJsonOptions))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.PutAsJsonAsync(alicesTaskUrl, new UpdateTaskRequest("Hacked", null, null), ApiJsonOptions))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.DeleteAsync(alicesTaskUrl)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await bob.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks", ApiJsonOptions))!.Items.Should().NotContain(task => task.Id == alicesTask.Id);
        (await bob.GetFromJsonAsync<TaskSummaryDto>("/api/tasks/summary", ApiJsonOptions))!.All.Should().Be(0);

        var alicesTaskAfterwards = await alice.GetFromJsonAsync<TaskDto>(alicesTaskUrl, ApiJsonOptions);
        alicesTaskAfterwards!.Title.Should().Be("Alice only");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithBlankTitle_Returns400(string blankTitle)
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(blankTitle, null, null), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithBlankTitleAndTooLongDescription_Returns400WithOneErrorListPerField()
    {
        var (client, _)                    = await apiFactory.CreateAuthenticatedClientAsync();
        var descriptionOneCharacterTooLong = new string('x', TaskItem.MaxDescriptionLength + 1);

        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("", descriptionOneCharacterTooLong, null), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem       = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errorsByField = problem.GetProperty("errors");
        errorsByField.GetProperty("title")[0].GetString().Should().Be("Title is required.");
        errorsByField.GetProperty("description").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task Create_WithPastDueDate_Returns400()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Too late", null, Today.AddDays(-2)), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ChangeStatus_WithUnknownStatusName_Returns400()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var createdTask = await client.CreateTaskAsync("Task");

        var response = await client.PostAsJsonAsync($"/api/tasks/{createdTask.Id}/status",
            new { status = "NotAStatus" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Status_FollowsTheWorkflow_AndReportsTheNextAllowedStep()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var task        = await client.CreateTaskAsync("Flow");
        task.AllowedTransitions.Should().Equal(TaskItemStatus.InProgress);

        var startedTask = await client.ChangeStatusAsync(task.Id, TaskItemStatus.InProgress);
        startedTask.AllowedTransitions.Should().Equal(TaskItemStatus.Done);

        var doneTask = await client.ChangeStatusAsync(task.Id, TaskItemStatus.Done);
        doneTask.AllowedTransitions.Should().Equal(TaskItemStatus.InProgress);

        var reopenedTask = await client.ChangeStatusAsync(task.Id, TaskItemStatus.InProgress);
        reopenedTask.Status.Should().Be(TaskItemStatus.InProgress);
    }

    [Fact]
    public async Task Status_SkippingInProgress_Returns400_WithTheReasonAndItsErrorCode()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var task        = await client.CreateTaskAsync("Flow");

        var response = await client.PostAsJsonAsync($"/api/tasks/{task.Id}/status", new ChangeTaskStatusRequest(TaskItemStatus.Done), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("detail").GetString().Should().Contain("can't move from Todo to Done");
        problem.GetProperty("code").GetString().Should().Be("invalid_status_transition");
    }

    [Fact]
    public async Task Edit_IgnoresAStatusInTheBody_AndKeepsTheCurrentStatus()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        var task        = await client.CreateTaskAsync("Flow");

        var bodyWithStatus = new { title = "Flow", status = "Done" };
        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", bodyWithStatus, ApiJsonOptions);

        (await response.Content.ReadFromJsonAsync<TaskDto>(ApiJsonOptions))!.Status.Should().Be(TaskItemStatus.Todo);
    }

    [Fact]
    public async Task Create_WithoutStartDate_StartsToday()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        (await client.CreateTaskAsync("A")).StartDate.Should().Be(Today);
    }

    [Fact]
    public async Task Create_WithStartAfterDue_Returns400()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("A", null, Today.AddDays(2), StartDate: Today.AddDays(5)), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Start date cannot be after the due date.");
    }

    [Fact]
    public async Task Get_UnknownId_Returns404()
    {
        var (client, _) = await apiFactory.CreateAuthenticatedClientAsync();
        (await client.GetAsync($"/api/tasks/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
