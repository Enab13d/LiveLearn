using LiveLearn.Streaming.Domain.ValueObjects;

namespace LiveLearn.Streaming.Application.Dto;


public sealed record ChatMessageDto(Guid SenderId, string SenderName, string Content, DateTimeOffset SentAt)
{
    public static ChatMessageDto From(ChatMessage message) =>
        new(message.SenderId, message.SenderName, message.Content, message.SentAt);
}
