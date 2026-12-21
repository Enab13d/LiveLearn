namespace LiveLearn.Assessment.Application.Dto;


public sealed record MyHomeworkSubmissionDto(
    Guid Id,
    string Content,
    string Status,
    string? InstructorFeedback,
    DateTimeOffset SubmittedAt
);
