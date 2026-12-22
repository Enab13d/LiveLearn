namespace LiveLearn.Contracts.Certificate;

public sealed record CertificateIssuedEvent(
    Guid CertificateId,
    Guid StudentId,
    Guid CourseId,
    string CourseTitle,
    DateTimeOffset IssuedAt
);
