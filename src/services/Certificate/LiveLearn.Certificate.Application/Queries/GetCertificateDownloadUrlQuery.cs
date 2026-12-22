using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Application.Dto;

namespace LiveLearn.Certificate.Application.Queries;

// Own certificate only: another student's certificate returns not found.
public sealed record GetCertificateDownloadUrlQuery(Guid CertificateId) : IQuery<CertificateDownloadUrlDto>;
