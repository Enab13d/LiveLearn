namespace LiveLearn.Assessment.Application.Dto;


// IsLocked is null for a student
public sealed record HomeworkDto(Guid Id, Guid TutorId, string Title, string Description, bool? IsLocked);
