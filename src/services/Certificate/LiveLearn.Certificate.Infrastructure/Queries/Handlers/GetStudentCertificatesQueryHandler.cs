using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Application.Dto;
using LiveLearn.Certificate.Application.Queries;
using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Infrastructure.Contexts;
using LiveLearn.Certificate.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Certificate.Infrastructure.Queries.Handlers;

internal sealed class GetStudentCertificatesQueryHandler(ICurrentUser currentUser, ReadDbContext dbContext)
    : IQueryHandler<GetStudentCertificatesQuery, IReadOnlyList<CertificateDto>>
{
    public async Task<Result<IReadOnlyList<CertificateDto>>> Handle(GetStudentCertificatesQuery request, CancellationToken ct)
    {
        var certificates = await dbContext.Set<CertificateReadModel>()
            .Where(c => c.StudentId == currentUser.UserId)
            .OrderByDescending(c => c.IssuedAt)
            .Select(c => new CertificateDto(c.Id, c.CourseId, c.CourseTitle, c.IssuedAt))
            .ToListAsync(ct);

        return certificates;
    }
}
