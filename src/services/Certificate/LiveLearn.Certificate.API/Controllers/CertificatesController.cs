using LiveLearn.Certificate.API.Extensions;
using LiveLearn.Certificate.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Certificate.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class CertificatesController(ISender mediator) : ControllerBase
{
    [HttpGet("my")]
    public async Task<IActionResult> GetMyCertificates(CancellationToken ct)
    {
        var result = await mediator.Send(new GetStudentCertificatesQuery(), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpGet("{id:guid}/download-url")]
    public async Task<IActionResult> GetDownloadUrl(Guid id, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCertificateDownloadUrlQuery(id), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }
}
