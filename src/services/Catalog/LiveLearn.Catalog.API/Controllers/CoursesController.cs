using LiveLearn.Catalog.API.Dto.QueryParameters;
using LiveLearn.Catalog.API.Dto.Requests;
using LiveLearn.Catalog.API.Extensions;
using LiveLearn.Catalog.Application.Commands;
using LiveLearn.Catalog.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LiveLearn.Catalog.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class CoursesController(ISender mediator) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetCatalog(
        [FromQuery] PageableQueryParams paging,
        CancellationToken ct,
        Guid? categoryId = null,
        Guid? tutorId = null,
        decimal? maxPrice = null,
        string? query = null
    )
    {
        var result = await mediator.Send(new GetCatalogQuery(paging.PageNumber, paging.PageSize, categoryId, tutorId, maxPrice, query), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMyCourses([FromQuery] PageableQueryParams paging, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyCoursesQuery(paging.PageNumber, paging.PageSize), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpGet("titles")]
    public async Task<IActionResult> GetCourseTitles([FromQuery] Guid[] ids, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCourseTitlesQuery(ids), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [AllowAnonymous]
    [HttpGet("{courseId:guid}")]
    public async Task<IActionResult> GetCourseDetails(Guid courseId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCourseByIdQuery(courseId), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpGet("{courseId:guid}/outline")]
    public async Task<IActionResult> GetLearningOutline(Guid courseId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetLearningOutlineQuery(courseId), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }


    [HttpPost]
    public async Task<IActionResult> CreateCourse([FromBody] RequestCourseDto request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new CreateCourseCommand(request.CategoryId, request.Title, request.Description, request.Price), ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetCourseDetails), new { courseId = result.Value.Id }, result.Value)
            : this.ToProblemResult(result.Errors);
    }

    [HttpPut("{courseId:guid}")]
    public async Task<IActionResult> UpdateCourse(Guid courseId, [FromBody] RequestCourseDto request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new UpdateCourseCommand(courseId, request.Title, request.Description, request.Price, request.CategoryId), ct);

        return result.IsSuccess ? Ok(result.Value) : this.ToProblemResult(result.Errors);
    }

    [HttpPost("{courseId:guid}/publish")]
    public async Task<IActionResult> PublishCourse(Guid courseId, CancellationToken ct)
    {
        var result = await mediator.Send(new PublishCourseCommand(courseId), ct);

        return result.IsSuccess ? Ok() : this.ToProblemResult(result.Errors);
    }

    // One-way, from Published only (409 otherwise). The course leaves the catalog and can't be bought
    // (Ordering's projection); enrolled students and the owner keep their access.
    [HttpPost("{courseId:guid}/archive")]
    public async Task<IActionResult> ArchiveCourse(Guid courseId, CancellationToken ct)
    {
        var result = await mediator.Send(new ArchiveCourseCommand(courseId), ct);

        return result.IsSuccess ? Ok() : this.ToProblemResult(result.Errors);
    }

}
