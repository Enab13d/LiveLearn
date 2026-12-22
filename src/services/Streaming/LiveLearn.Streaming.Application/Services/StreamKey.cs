using System.Security.Cryptography;
using System.Text;

namespace LiveLearn.Streaming.Application.Services;


// The secret OBS publishes with. Only its hash is stored, so a leaked database can't publish to a session.
public static class StreamKey
{
    public static string Generate() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string streamKey) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(streamKey)));
}
