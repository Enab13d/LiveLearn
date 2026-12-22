using System.Text.RegularExpressions;

namespace LiveLearn.Identity.Application.Services;

// Rules and object keys for user avatars. The user uploads to a private staging key; confirming
// checks the upload and copies it to the public key, so nothing unchecked is ever public and the
// upload URL can't overwrite a confirmed image.
public static partial class UserAvatar
{
    public const long MaxSizeBytes = 2 * 1024 * 1024;

    // content type → file extension of the stored object
    public static readonly IReadOnlyDictionary<string, string> Extensions = new Dictionary<string, string>
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
    };

    private const string UploadFolder = "avatar-uploads";
    // public-read folder of the media bucket (minio init.sh)
    private const string PublicFolder = "user-avatars";

    // A new file name per upload, so a replaced avatar never serves a stale cached image.
    public static string NewUploadKey(Guid userId, string contentType) =>
        $"{UploadFolder}/{userId}/{Guid.NewGuid()}{Extensions[contentType]}";

    // The server makes every upload key, so anything but that exact shape for this user is
    // refused: no other user's key, no dot segments or URL characters.
    public static bool IsUploadKeyOf(Guid userId, string key)
    {
        var match = UploadKeyPattern().Match(key);
        return match.Success && Guid.Parse(match.Groups["user"].Value) == userId;
    }

    public static string PublicKeyFor(string uploadKey) => PublicFolder + uploadKey[UploadFolder.Length..];

    [GeneratedRegex(@"^avatar-uploads/(?<user>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\.(jpg|png|webp)\z")]
    private static partial Regex UploadKeyPattern();
}
