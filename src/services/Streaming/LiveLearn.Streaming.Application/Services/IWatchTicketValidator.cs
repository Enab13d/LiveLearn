namespace LiveLearn.Streaming.Application.Services;


// Verifies a Catalog-signed watch ticket with Catalog's public key.
public interface IWatchTicketValidator
{
    // Null when the signature, issuer or audience is invalid, or the ticket is for another video. Lifetime (nbf, exp) is
    // not checked: starting playback needs an unexpired ticket, while playlists stay valid until the playback deadline.
    ValidatedWatchTicket? Validate(string ticket, Guid videoId);
}
