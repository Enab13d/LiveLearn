namespace LiveLearn.Certificate.Infrastructure.Models;

internal sealed class CertificateReadModel
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public DateTimeOffset IssuedAt { get; set; }
    public string StorageKey { get; set; } = string.Empty;
}
