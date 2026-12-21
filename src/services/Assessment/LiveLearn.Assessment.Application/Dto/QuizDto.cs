namespace LiveLearn.Assessment.Application.Dto;

// IsLocked is null for a student, who gets no correct answers either
public sealed record QuizDto(Guid Id, string Title, int PassingScore, bool? IsLocked, IReadOnlyList<QuestionDto> Questions);
