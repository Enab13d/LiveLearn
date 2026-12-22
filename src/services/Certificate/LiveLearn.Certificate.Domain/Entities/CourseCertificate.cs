using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Domain.DomainEvents;

namespace LiveLearn.Certificate.Domain.Entities;


// Not `Certificate`: it would clash with the LiveLearn.Certificate namespace (as Notification's UserNotification).
// One per (StudentId, CourseId), even after a repurchase; the name and title are frozen at issue time.
public sealed class CourseCertificate : AggregateRoot<Guid>
{
    public Guid StudentId { get; private set; }

    public Guid CourseId { get; private set; }

    public string StudentName { get; private set; } = string.Empty;

    public string CourseTitle { get; private set; } = string.Empty;

    public DateTimeOffset IssuedAt { get; private set; }

    // Object key of the PDF in the certificates bucket.
    public string StorageKey { get; private set; } = string.Empty;

    private CourseCertificate() { }

    public static CourseCertificate Create(
        Guid id, Guid studentId, Guid courseId, string studentName, string courseTitle, DateTimeOffset issuedAt, string storageKey)
    {
        CourseCertificate certificate = new()
        {
            Id = id,
            StudentId = studentId,
            CourseId = courseId,
            StudentName = studentName,
            CourseTitle = courseTitle,
            IssuedAt = issuedAt,
            StorageKey = storageKey,
        };

        certificate.RaiseDomainEvent(new CertificateIssuedDomainEvent(id, studentId, courseId, courseTitle, issuedAt));

        return certificate;
    }
}
