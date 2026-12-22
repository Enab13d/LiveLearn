using LiveLearn.Identity.API.Dto.Requests;
using LiveLearn.Identity.API.Extensions;
using LiveLearn.Identity.Application.Authorization;
using LiveLearn.Identity.Application.Commands;
using LiveLearn.Identity.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Identity.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class UsersController(ISender mediator) : ControllerBase
{
    [Authorize(Policy = AuthorizationPolicies.AdminPolicy)]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUserProfile(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetUserProfileQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfileData(CancellationToken ct)
    {
        var result = await mediator.Send(new GetCurrentUserProfileQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    // The upload URL accepts one PUT with exactly this Content-Type; nothing changes until PUT profile/avatar.
    [HttpPost("profile/avatar/upload-url")]
    public async Task<IActionResult> RequestAvatarUpload([FromBody] RequestAvatarUploadDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new RequestAvatarUploadCommand(request.ContentType), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpPut("profile/avatar")]
    public async Task<IActionResult> SetAvatar([FromBody] SetAvatarDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new SetAvatarCommand(request.Key), ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> SyncAuthData(CancellationToken ct)
    {
        var result = await mediator.Send(new ProvisionUserCommand(), ct);
        return result.IsSuccess ? NoContent() : this.ToProblemResult(result.Errors);
    }
}
