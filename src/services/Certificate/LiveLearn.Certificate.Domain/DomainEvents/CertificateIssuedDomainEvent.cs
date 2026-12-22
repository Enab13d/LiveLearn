using LiveLearn.BuildingBlocks;

namespace LiveLearn.Certificate.Domain.DomainEvents;


public sealed record CertificateIssuedDomainEvent(
    Guid CertificateId, Guid StudentId, Guid CourseId, string CourseTitle, DateTimeOffset IssuedAt) : IDomainEvent;
