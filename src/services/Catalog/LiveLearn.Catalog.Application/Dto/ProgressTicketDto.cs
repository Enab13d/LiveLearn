namespace LiveLearn.Catalog.Application.Dto;

public sealed record ProgressTicketDto(string Ticket, Guid VideoId, DateTimeOffset ExpiresAt);
