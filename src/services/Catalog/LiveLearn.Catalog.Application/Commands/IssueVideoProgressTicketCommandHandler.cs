using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Repositories;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Domain.Errors;

namespace LiveLearn.Catalog.Application.Commands;

// Owner only: the ticket names the lecture's current video, so after a re-upload the client needs a new one.
internal sealed class IssueVideoProgressTicketCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IVideoProgressTicketSigner ticketSigner) : ICommandHandler<IssueVideoProgressTicketCommand, ProgressTicketDto>
{
    public async Task<Result<ProgressTicketDto>> Handle(IssueVideoProgressTicketCommand request, CancellationToken ct)
    {
        var course = await courseRepository.GetByIdAsync(request.CourseId, ct);
        if (course is null) return Result<ProgressTicketDto>.Failure(CourseErrors.NotFound);

        if (course.TutorId != currentUser.UserId) return Result<ProgressTicketDto>.Failure(CourseErrors.Forbidden);

        var videoId = course.GetLectureVideoId(request.LectureId);
        if (!videoId.IsSuccess) return Result<ProgressTicketDto>.Failure(videoId.Errors);

        return ticketSigner.IssueProgressTicket(currentUser.UserId, videoId.Value);
    }
}
