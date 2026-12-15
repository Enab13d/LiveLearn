using LiveLearn.Streaming.API.Extensions;
using LiveLearn.Streaming.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Streaming.API.Controllers;


[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class VideosController(ISender mediator) : ControllerBase
{
    // The ticket comes from Catalog (US-CA04). 403 for an invalid or expired ticket or one issued to another
    // user, 409 while the video is still processing.
    [HttpGet("{id:guid}/stream-url")]
    public async Task<IActionResult> GetStreamUrl(Guid id, [FromQuery] string ticket, CancellationToken ct)
    {
        var result = await mediator.Send(new GetStreamUrlQuery(id, ticket), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }
}
