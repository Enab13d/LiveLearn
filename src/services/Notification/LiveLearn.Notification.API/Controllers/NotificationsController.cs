using LiveLearn.Notification.API.Dto.QueryParameters;
using LiveLearn.Notification.API.Extensions;
using LiveLearn.Notification.Application.Commands;
using LiveLearn.Notification.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Notification.API.Controllers;


// Everything is scoped to the caller (plus the Admins audience for admins); another user's notification is a 404.
[Authorize]
[ApiController]
[Route("api/notifications")]
public sealed class NotificationsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetNotifications([FromQuery] PageableQueryParams query, CancellationToken ct)
    {
        var result = await mediator.Send(new GetNotificationsQuery(query.PageNumber, query.PageSize), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new MarkNotificationReadCommand(id), ct);

        return result.IsSuccess ? NoContent() : this.ToProblemResult(result.Errors);
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var result = await mediator.Send(new MarkAllNotificationsReadCommand(), ct);

        return result.IsSuccess ? NoContent() : this.ToProblemResult(result.Errors);
    }
}
