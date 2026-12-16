namespace LiveLearn.Streaming.Application.Services;


// Verifies a Catalog-signed progress ticket, issued only to the course owner, with Catalog's public key.
public interface IVideoProgressTicketValidator
{
    // The user the ticket was issued to. Null when the signature, issuer, audience, type or lifetime is invalid, or
    // the ticket is for another video.
    Guid? Validate(string ticket, Guid videoId);
}
