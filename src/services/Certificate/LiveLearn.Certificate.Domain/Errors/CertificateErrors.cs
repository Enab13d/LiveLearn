using LiveLearn.BuildingBlocks;

namespace LiveLearn.Certificate.Domain.Errors;


public static class CertificateErrors
{
    private static readonly string _prefix = nameof(CertificateErrors);

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Certificate was not found");
}
