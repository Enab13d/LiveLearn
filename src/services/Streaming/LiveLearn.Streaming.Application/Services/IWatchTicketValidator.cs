namespace LiveLearn.Streaming.Application.Services;


// Verifies a Catalog-signed watch ticket with Catalog's public key.
public interface IWatchTicketValidator
{
    // Null when the signature, issuer, audience or expiry is invalid, or the ticket is for another video.
    ValidatedWatchTicket? Validate(string ticket, Guid videoId);
}
