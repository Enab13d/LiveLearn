namespace LiveLearn.Certificate.Application.Services;


public sealed record CertificatePdfContent(Guid CertificateId, string StudentName, string CourseTitle, DateTimeOffset IssuedAt);

public interface IPdfGenerator
{
    byte[] Generate(CertificatePdfContent content);
}
