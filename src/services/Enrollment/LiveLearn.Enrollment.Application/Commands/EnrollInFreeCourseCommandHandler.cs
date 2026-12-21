using LiveLearn.BuildingBlocks;
using LiveLearn.Enrollment.Application.Repositories;
using LiveLearn.Enrollment.Application.Services;
using LiveLearn.Enrollment.Domain.Entities;
using LiveLearn.Enrollment.Domain.Enums;
using LiveLearn.Enrollment.Domain.Errors;

namespace LiveLearn.Enrollment.Application.Commands;

internal sealed class EnrollInFreeCourseCommandHandler(
    IEnrollmentRepository enrollmentRepository,
    ICourseFactsLookup courseFacts,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<EnrollInFreeCourseCommand>
{
    public async Task<Result> Handle(EnrollInFreeCourseCommand request, CancellationToken ct)
    {
        var studentId = currentUser.UserId;

        var enrollment = await enrollmentRepository.GetByStudentAndCourseAsync(studentId, request.CourseId, ct);

        // A double click or a second tab: access is already there.
        if (enrollment is not null && enrollment.Status != EnrollmentStatus.Revoked)
            return Result.Success();

        // A removal by an administrator can't be undone by the student.
        if (enrollment?.RevocationReason == RevocationReason.AdminRemoval)
            return Result.Failure(EnrollmentErrors.RemovedByAdmin);

        // No row until CoursePublishedEvent has been applied: a draft or unknown course.
        var course = await courseFacts.GetAsync(request.CourseId, ct);
        if (course is null) return Result.Failure(EnrollmentErrors.CourseNotFound);

        var check = course.CheckFreeEnrollment(studentId);
        if (!check.IsSuccess) return check;

        var now = timeProvider.GetUtcNow();

        // A concurrent duplicate fails on the (StudentId, CourseId) unique index.
        if (enrollment is null)
            await enrollmentRepository.AddAsync(
                CourseEnrollment.Create(Guid.NewGuid(), studentId, request.CourseId, course.Snapshot, now,
                    orderId: null, orderLineId: null), ct);
        else
            // Refunded paid access to a course that has since turned free.
            enrollment.Reactivate(course.Snapshot, now, orderId: null, orderLineId: null);

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
