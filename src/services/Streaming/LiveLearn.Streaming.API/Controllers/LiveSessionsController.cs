using LiveLearn.Streaming.API.Dto.Requests;
using LiveLearn.Streaming.API.Extensions;
using LiveLearn.Streaming.Application.Commands;
using LiveLearn.Streaming.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Streaming.API.Controllers;


// Tickets come from Catalog (POST /api/courses/{id}/live/host-ticket and /watch-ticket).
[Authorize]
[ApiController]
[Route("api/live-sessions")]
public sealed class LiveSessionsController(ISender mediator) : ControllerBase
{
    // 403 for an invalid or expired host ticket, 409 when the course is already live.
    [HttpPost]
    public async Task<IActionResult> Start([FromBody] StartLiveSessionRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new StartLiveSessionCommand(request.HostTicket, request.Title), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    // Host only; ending an ended session is a success.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> End(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new EndLiveSessionCommand(id), ct);

        return result.IsSuccess ? NoContent() : this.ToProblemResult(result.Errors);
    }

    // 403 for an invalid or expired watch ticket, 404 when the course isn't live.
    [HttpGet("active")]
    public async Task<IActionResult> GetActive([FromQuery] Guid courseId, [FromQuery] string ticket, CancellationToken ct)
    {
        var result = await mediator.Send(new GetActiveLiveSessionQuery(courseId, ticket), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }
}
