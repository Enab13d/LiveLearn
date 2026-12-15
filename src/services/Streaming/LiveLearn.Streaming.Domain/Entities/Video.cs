using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.DomainEvents;
using LiveLearn.Streaming.Domain.Enums;

namespace LiveLearn.Streaming.Domain.Entities;


// A lecture video uploaded to Catalog's raw bucket. The Id is Catalog's VideoId, so a redelivered
// LectureVideoUploadedEvent finds the existing video. Ownership and access stay in Catalog.
public sealed class Video : AggregateRoot<Guid>
{
    public Guid LectureId { get; private set; }

    public Guid CourseId { get; private set; }

    public VideoStatus Status { get; private set; }

    // Relative to the raw-videos bucket.
    public string RawObjectKey { get; private set; } = null!;

    // Relative to the HLS bucket; null until Ready.
    public string? HlsKeyPrefix { get; private set; }

    // Null until Ready.
    public TimeSpan? Duration { get; private set; }

    // Size of the raw upload; null until Ready.
    public long? FileSizeBytes { get; private set; }

    private Video() { }

    public static Video Create(Guid videoId, Guid lectureId, Guid courseId, string rawObjectKey)
    {
        var video = new Video()
        {
            Id = videoId,
            LectureId = lectureId,
            CourseId = courseId,
            RawObjectKey = rawObjectKey,
            Status = VideoStatus.Processing,
        };

        video.RaiseDomainEvent(new VideoCreatedDomainEvent(videoId));

        return video;
    }

    // Only from Processing; a repeated call is a no-op.
    public void MarkReady(string hlsKeyPrefix, TimeSpan duration, long fileSizeBytes, DateTimeOffset completedAt)
    {
        if (Status != VideoStatus.Processing) return;

        Status = VideoStatus.Ready;
        HlsKeyPrefix = hlsKeyPrefix;
        Duration = duration;
        FileSizeBytes = fileSizeBytes;
        RaiseDomainEvent(new VideoTranscodingCompletedDomainEvent(Id, LectureId, CourseId, duration, completedAt));
    }

    // A viewer who starts before the watch ticket expires can watch the video to the end.
    public DateTimeOffset GetPlaybackDeadline(DateTimeOffset ticketExpiresAt) => ticketExpiresAt + (Duration ?? TimeSpan.Zero);

    // Only from Processing; a repeated call is a no-op.
    public void MarkFailed(DateTimeOffset failedAt)
    {
        if (Status != VideoStatus.Processing) return;

        Status = VideoStatus.Failed;
        RaiseDomainEvent(new VideoTranscodingFailedDomainEvent(Id, LectureId, CourseId, failedAt));
    }
}
