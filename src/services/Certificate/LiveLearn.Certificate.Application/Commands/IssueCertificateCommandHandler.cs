using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Application.Repositories;
using LiveLearn.Certificate.Application.Services;
using LiveLearn.Certificate.Domain.Entities;
using LiveLearn.Certificate.Domain.Errors;

namespace LiveLearn.Certificate.Application.Commands;


// One certificate per (StudentId, CourseId): an issued one is a success, even after a repurchase. The PDF is
// uploaded before the commit under a key fixed by (StudentId, CourseId), so a retry overwrites it instead of
// leaving a second file. A concurrent duplicate fails on the unique index and its retry finds this one, but its
// upload may have overwritten the PDF with another certificate ID; accepted, since Enrollment publishes
// CourseCompletedEvent once per enrollment and the inbox serializes redeliveries of one message.
internal sealed class IssueCertificateCommandHandler(
    ICertificateRepository certificateRepository,
    ICertificateDetailsLookup detailsLookup,
    IPdfGenerator pdfGenerator,
    ICertificateStorage storage,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<IssueCertificateCommand>
{
    public async Task<Result> Handle(IssueCertificateCommand request, CancellationToken ct)
    {
        if (await certificateRepository.ExistsAsync(request.StudentId, request.CourseId, ct))
            return Result.Success();

        var details = await detailsLookup.GetAsync(request.StudentId, request.CourseId, ct);
        if (details is null)
            return Result.Failure(CertificateErrors.DetailsUnavailable);

        var certificateId = Guid.CreateVersion7();
        var issuedAt = timeProvider.GetUtcNow();
        var storageKey = $"{request.StudentId}/{request.CourseId}.pdf";

        var pdf = pdfGenerator.Generate(new CertificatePdfContent(certificateId, details.StudentName, details.CourseTitle, issuedAt));
        await storage.UploadAsync(storageKey, pdf, ct);

        var certificate = CourseCertificate.Create(
            certificateId, request.StudentId, request.CourseId, details.StudentName, details.CourseTitle, issuedAt, storageKey);
        certificateRepository.Add(certificate);

        await unitOfWork.CommitAsync(ct);
        return Result.Success();
    }
}
