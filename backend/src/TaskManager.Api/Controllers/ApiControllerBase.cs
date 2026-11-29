using MediatR;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Extensions;

namespace TaskManager.Api.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase(ISender sender) : ControllerBase
{
    protected ISender Sender { get; } = sender;

    protected Guid CurrentUserId => User.GetUserIdFromSubjectClaim();
}
