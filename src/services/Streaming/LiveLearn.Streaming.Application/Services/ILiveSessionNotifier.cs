using LiveLearn.Streaming.Application.Dto;

namespace LiveLearn.Streaming.Application.Services;


// Pushes a live session's chat and end to the viewers connected to this instance.
public interface ILiveSessionNotifier
{
    Task MessageReceivedAsync(Guid sessionId, ChatMessageDto message, CancellationToken ct);

    Task SessionEndedAsync(Guid sessionId, CancellationToken ct);
}
