using LiveLearn.Streaming.API.Dto.Requests;
using LiveLearn.Streaming.API.Extensions;
using LiveLearn.Streaming.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Streaming.API.Controllers;


// Called by MediaMTX on the private network only: the gateway routes /streaming/api/** and never /internal/**.
// Any 2xx allows the publish or read; the 401 refuses it.
[Authorize]
[ApiController]
[Route("internal/mediamtx")]
public sealed class MediaMtxAuthController(ISender mediator) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("auth")]
    public async Task<IActionResult> Authorize([FromBody] MediaMtxAuthRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new AuthorizeLiveMediaCommand(request.Action, request.Protocol, request.Path, request.Token), ct);

        return result.IsSuccess ? Ok() : this.ToProblemResult(result.Errors);
    }
}
