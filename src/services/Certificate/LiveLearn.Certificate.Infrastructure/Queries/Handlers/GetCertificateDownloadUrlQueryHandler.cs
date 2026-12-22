using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Application.Dto;
using LiveLearn.Certificate.Application.Queries;
using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Domain.Errors;
using LiveLearn.Certificate.Infrastructure.Contexts;
using LiveLearn.Certificate.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Certificate.Infrastructure.Queries.Handlers;

internal sealed class GetCertificateDownloadUrlQueryHandler(
    ICurrentUser currentUser,
    ReadDbContext dbContext,
    ICertificateStorage storage) : IQueryHandler<GetCertificateDownloadUrlQuery, CertificateDownloadUrlDto>
{
    public async Task<Result<CertificateDownloadUrlDto>> Handle(GetCertificateDownloadUrlQuery request, CancellationToken ct)
    {
        var storageKey = await dbContext.Set<CertificateReadModel>()
            .Where(c => c.Id == request.CertificateId && c.StudentId == currentUser.UserId)
            .Select(c => c.StorageKey)
            .FirstOrDefaultAsync(ct);

        if (storageKey is null) return Result<CertificateDownloadUrlDto>.Failure(CertificateErrors.NotFound);

        return new CertificateDownloadUrlDto(await storage.GetDownloadUrlAsync(storageKey, ct));
    }
}
