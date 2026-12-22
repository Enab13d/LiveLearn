using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Application.Dto;

namespace LiveLearn.Certificate.Application.Queries;

// The caller's own certificates, newest first.
public sealed record GetStudentCertificatesQuery : IQuery<IReadOnlyList<CertificateDto>>;
