using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface IAccessTokenIssuer
{
    AccessToken IssueFor(User user);
}
