using LiveLearn.Catalog.API.Extensions;
using LiveLearn.Catalog.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Catalog.API.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:guid}/live")]
public sealed class LiveTicketsController(ISender mediator) : ControllerBase
{
    [HttpPost("host-ticket")]
    public async Task<IActionResult> IssueHostTicket(Guid courseId, CancellationToken ct)
    {
        var result = await mediator.Send(new IssueLiveHostTicketCommand(courseId), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpPost("watch-ticket")]
    public async Task<IActionResult> IssueWatchTicket(Guid courseId, CancellationToken ct)
    {
        var result = await mediator.Send(new IssueLiveWatchTicketCommand(courseId), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }
}
