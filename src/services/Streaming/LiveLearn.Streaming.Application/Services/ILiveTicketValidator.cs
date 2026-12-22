namespace LiveLearn.Streaming.Application.Services;


// Verifies Catalog-signed live tickets with Catalog's public key. Both return null when the signature, issuer,
// audience or lifetime is invalid.
public interface ILiveTicketValidator
{
    // Issued only to the course owner; the course comes from the ticket.
    ValidatedLiveTicket? ValidateHostTicket(string ticket);

    // Issued to the owner, an admin or an enrolled student; null as well when the ticket is for another course.
    Guid? ValidateWatchTicket(string ticket, Guid courseId);
}
