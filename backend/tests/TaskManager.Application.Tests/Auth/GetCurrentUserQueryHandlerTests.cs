using TaskManager.Application.Auth.Queries.GetCurrentUser;
using TaskManager.Application.Common;
using TaskManager.Application.Dtos;

namespace TaskManager.Application.Tests.Auth;

public sealed class GetCurrentUserQueryHandlerTests : AuthHandlerTests
{
    private readonly GetCurrentUserQueryHandler _handler;

    public GetCurrentUserQueryHandlerTests() => _handler = new GetCurrentUserQueryHandler(UserRepository);

    [Fact]
    public async Task Handle_ReturnsTheUserBehindTheToken()
    {
        var user = GivenExistingUser();

        var currentUser = await _handler.Handle(new GetCurrentUserQuery(user.Id), CancellationToken.None);

        currentUser.Should().Be(new UserDto(user.Id, "john@example.com", "John"));
    }

    [Fact]
    public async Task Handle_WhenTheUserNoLongerExists_ThrowsNotFound()
    {
        var getCurrentUser = () => _handler.Handle(new GetCurrentUserQuery(Guid.NewGuid()), CancellationToken.None);

        await getCurrentUser.Should().ThrowAsync<NotFoundException>();
    }
}
