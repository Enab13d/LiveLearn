using System.Text.RegularExpressions;

namespace LiveLearn.Catalog.Application.Services;

// Rules and object keys for course thumbnails. The owner uploads to a private staging key; confirming
// checks the upload and copies it to the public key, so nothing unchecked is ever public and the
// upload URL can't overwrite a confirmed image.
public static partial class CourseThumbnail
{
    public const long MaxSizeBytes = 5 * 1024 * 1024;

    // content type → file extension of the stored object
    public static readonly IReadOnlyDictionary<string, string> Extensions = new Dictionary<string, string>
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
    };

    private const string UploadFolder = "thumbnail-uploads";
    // the only public-read folder of the bucket
    private const string PublicFolder = "course-thumbnails";

    // A new file name per upload, so a replaced thumbnail never serves a stale cached image.
    public static string NewUploadKey(Guid courseId, string contentType) =>
        $"{UploadFolder}/{courseId}/{Guid.NewGuid()}{Extensions[contentType]}";

    // The server makes every upload key, so anything but that exact shape for this course is
    // refused: no other course's key, no dot segments or URL characters.
    public static bool IsUploadKeyOf(Guid courseId, string key)
    {
        var match = UploadKeyPattern().Match(key);
        return match.Success && Guid.Parse(match.Groups["course"].Value) == courseId;
    }

    public static string PublicKeyFor(string uploadKey) => PublicFolder + uploadKey[UploadFolder.Length..];

    [GeneratedRegex(@"^thumbnail-uploads/(?<course>[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\.(jpg|png|webp)$")]
    private static partial Regex UploadKeyPattern();
}
