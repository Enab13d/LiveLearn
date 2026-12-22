using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Services;

// Short-lived tickets for a course's live sessions in Streaming: a host ticket lets the owner start one,
// a watch ticket lets an owner, admin or enrolled student watch and chat.
public interface ILiveTicketSigner
{
    public LiveTicketDto IssueHostTicket(Guid userId, Guid courseId);

    public LiveTicketDto IssueWatchTicket(Guid userId, Guid courseId);
}
