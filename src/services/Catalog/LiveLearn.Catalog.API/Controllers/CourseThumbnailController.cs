using LiveLearn.Catalog.API.Dto.Requests;
using LiveLearn.Catalog.API.Extensions;
using LiveLearn.Catalog.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Catalog.API.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:guid}/thumbnail")]
public sealed class CourseThumbnailController(ISender mediator) : ControllerBase
{
    [HttpPost("upload-url")]
    public async Task<IActionResult> RequestThumbnailUpload(Guid courseId, [FromBody] RequestThumbnailUploadDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new RequestCourseThumbnailUploadCommand(courseId, request.ContentType), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpPut]
    public async Task<IActionResult> SetThumbnail(Guid courseId, [FromBody] RequestSetThumbnailDto request, CancellationToken ct)
    {
        var result = await mediator.Send(new SetCourseThumbnailCommand(courseId, request.Key), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }
}
