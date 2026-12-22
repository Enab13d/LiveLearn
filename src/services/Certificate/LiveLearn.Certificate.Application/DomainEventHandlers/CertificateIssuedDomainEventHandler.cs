using LiveLearn.BuildingBlocks;
using LiveLearn.Certificate.Domain.DomainEvents;
using LiveLearn.Contracts.Certificate;

namespace LiveLearn.Certificate.Application.DomainEventHandlers;


// Tells the student's side (notifications); staged in the outbox and saved with the certificate.
internal sealed class CertificateIssuedDomainEventHandler(IEventBus eventBus) : IDomainEventHandler<CertificateIssuedDomainEvent>
{
    public async Task Handle(CertificateIssuedDomainEvent notification, CancellationToken ct)
    {
        await eventBus.PublishAsync(new CertificateIssuedEvent(
            notification.CertificateId,
            notification.StudentId,
            notification.CourseId,
            notification.CourseTitle,
            notification.IssuedAt), ct);
    }
}
