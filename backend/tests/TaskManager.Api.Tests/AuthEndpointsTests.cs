using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Dtos;
using TaskManager.Domain.Entities;
using static TaskManager.Api.Tests.TaskManagerApiFactory;

namespace TaskManager.Api.Tests;

[Collection(ApiTestCollection.Name)]
public class AuthEndpointsTests(TaskManagerApiFactory apiFactory)
{
    [Fact]
    public async Task Health_IsReachableWithoutToken()
    {
        var response = await apiFactory.CreateClient().GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ValidlySignedTokenOfAUserNotInTheDatabase_Returns401()
    {
        var userNeverSaved = User.Create("ghost@example.com", "Ghost", DateTime.UtcNow);
        var tokenValue = apiFactory.Services.GetRequiredService<IAccessTokenIssuer>().IssueFor(userNeverSaved).Value;
        var client = apiFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenValue);

        (await client.GetAsync("/api/tasks")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_ReturnsCreatedWithToken()
    {
        var response = await apiFactory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("new.user@example.com", "New User", "Passw0rd!"), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>(ApiJsonOptions);
        authResponse!.AccessToken.Should().NotBeNullOrWhiteSpace();
        authResponse.User.Email.Should().Be("new.user@example.com");
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var client          = apiFactory.CreateClient();
        var registerRequest = new RegisterRequest("dup@example.com", "Dup", "Passw0rd!");
        (await client.PostAsJsonAsync("/api/auth/register", registerRequest, ApiJsonOptions)).EnsureSuccessStatusCode();

        var secondResponse = await client.PostAsJsonAsync("/api/auth/register", registerRequest with { Email = "DUP@example.com" }, ApiJsonOptions);

        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_WeakPassword_Returns400WithFieldError()
    {
        var response = await apiFactory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("weak@example.com", "Weak", "123"), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(ApiJsonOptions);
        problem!.Extensions.Should().ContainKey("errors");
    }

    [Fact]
    public async Task Login_SeededDemoUser_Succeeds()
    {
        var response = await apiFactory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("demo@taskmanager.dev", "Demo123!"), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var response = await apiFactory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("demo@taskmanager.dev", "wrong-password1"), ApiJsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithoutToken_Returns401()
    {
        var response = await apiFactory.CreateClient().GetAsync("/api/auth/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithTamperedToken_Returns401()
    {
        var (client, auth)                         = await apiFactory.CreateAuthenticatedClientAsync();
        var tokenWithForgedSignatureEnd            = auth.AccessToken[..^4] + "AAAA";
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenWithForgedSignatureEnd);

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_WithToken_ReturnsCurrentUser()
    {
        var (client, auth) = await apiFactory.CreateAuthenticatedClientAsync();

        var currentUser = await client.GetFromJsonAsync<UserDto>("/api/auth/me", ApiJsonOptions);

        currentUser!.Id.Should().Be(auth.User.Id);
    }
}
