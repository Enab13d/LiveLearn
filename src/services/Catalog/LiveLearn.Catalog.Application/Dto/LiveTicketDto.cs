namespace LiveLearn.Catalog.Application.Dto;

public sealed record LiveTicketDto(string Ticket, Guid CourseId, DateTimeOffset ExpiresAt);
