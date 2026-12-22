namespace LiveLearn.Certificate.Application.Dto;

public sealed record CertificateDto(Guid Id, Guid CourseId, string CourseTitle, DateTimeOffset IssuedAt);
