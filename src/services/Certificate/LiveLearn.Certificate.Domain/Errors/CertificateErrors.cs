using LiveLearn.BuildingBlocks;

namespace LiveLearn.Certificate.Domain.Errors;


public static class CertificateErrors
{
    private static readonly string _prefix = nameof(CertificateErrors);

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Certificate was not found");

    // The student's name or the course title hasn't been projected yet; the consumer retries.
    public static Error DetailsUnavailable => Error.Conflict($"{_prefix}.DetailsUnavailable", "Student name or course title is not available yet");
}
