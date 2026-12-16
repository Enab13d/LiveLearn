using LiveLearn.Catalog.Application.Dto;

namespace LiveLearn.Catalog.Application.Services;

// Short-lived tickets that let a course owner follow a video's transcoding progress in Streaming.
public interface IVideoProgressTicketSigner
{
    public ProgressTicketDto IssueProgressTicket(Guid userId, Guid videoId);
}
