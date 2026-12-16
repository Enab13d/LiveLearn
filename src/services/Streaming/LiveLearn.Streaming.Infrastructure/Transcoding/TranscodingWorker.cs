using LiveLearn.Streaming.Application.Commands;
using LiveLearn.Streaming.Application.Messages;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Enums;
using MassTransit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Streaming.Infrastructure.Transcoding;


// Transcodes one video at a time. State changes go through commands, whose domain-event handlers publish the
// integration events via the outbox. Progress is the exception (see PublishProgressAsync).
internal sealed class TranscodingWorker(
    ITranscodeQueue transcodeQueue,
    IServiceScopeFactory scopeFactory,
    IStorageService storageService,
    FfmpegTranscoder transcoder,
    IBus bus,
    ILogger<TranscodingWorker> logger) : BackgroundService
{
    private const int ProgressStepPercent = 5;

    // ffmpeg's progress is read on the same loop that drains its output, so a broker outage must not hold it up.
    private static readonly TimeSpan ProgressPublishTimeout = TimeSpan.FromSeconds(2);

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".m3u8"] = "application/vnd.apple.mpegurl",
        [".ts"] = "video/mp2t",
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RequeueProcessingVideosAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var videoId = await transcodeQueue.DequeueAsync(stoppingToken);

            try
            {
                await TranscodeAsync(videoId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Shutting down: the video stays Processing and is re-queued on the next start.
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Transcoding video {VideoId} failed", videoId);
                await MarkFailedAsync(videoId, stoppingToken);
            }
        }
    }

    // The queue lives in memory: jobs queued before a restart, or interrupted by it, are lost.
    private async Task RequeueProcessingVideosAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var videoRepository = scope.ServiceProvider.GetRequiredService<IVideoRepository>();

        var videoIds = await videoRepository.GetProcessingIdsAsync(ct);
        foreach (var videoId in videoIds)
            await transcodeQueue.EnqueueAsync(videoId, ct);

        if (videoIds.Count > 0)
            logger.LogInformation("Re-queued {Count} videos still processing", videoIds.Count);
    }

    private async Task TranscodeAsync(Guid videoId, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var videoRepository = scope.ServiceProvider.GetRequiredService<IVideoRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // A duplicate job (redelivery, startup sweep) finds the video already finished.
        var video = await videoRepository.GetByIdAsync(videoId, ct);
        if (video is not { Status: VideoStatus.Processing })
        {
            logger.LogInformation("Skipping video {VideoId}: not processing", videoId);
            return;
        }

        var workDir = Path.Combine(Path.GetTempPath(), "livelearn-transcode", videoId.ToString("N"));
        var hlsDir = Path.Combine(workDir, "hls");
        Directory.CreateDirectory(hlsDir);

        try
        {
            // ffmpeg needs a seekable file, not the S3 response stream.
            var inputPath = Path.Combine(workDir, "input");
            await using (var raw = await storageService.OpenRawVideoAsync(video.RawObjectKey, ct))
            await using (var file = File.Create(inputPath))
                await raw.CopyToAsync(file, ct);

            var fileSizeBytes = new FileInfo(inputPath).Length;
            var probe = await transcoder.ProbeAsync(inputPath, ct);
            var publishedPercent = 0;
            await transcoder.TranscodeToHlsAsync(inputPath, hlsDir, probe, async percent =>
            {
                var step = percent / ProgressStepPercent * ProgressStepPercent;
                if (step <= publishedPercent) return;

                publishedPercent = step;
                await PublishProgressAsync(videoId, step, ct);
            }, ct);

            var hlsKeyPrefix = videoId.ToString();
            foreach (var path in Directory.EnumerateFiles(hlsDir, "*", SearchOption.AllDirectories))
            {
                var key = $"{hlsKeyPrefix}/{Path.GetRelativePath(hlsDir, path).Replace('\\', '/')}";
                var contentType = ContentTypes.GetValueOrDefault(Path.GetExtension(path), "application/octet-stream");

                await using var content = File.OpenRead(path);
                await storageService.UploadHlsFileAsync(key, content, contentType, ct);
            }

            var result = await mediator.Send(
                new CompleteTranscodingCommand(videoId, hlsKeyPrefix, probe.Duration, fileSizeBytes), ct);
            // Left Processing, the sweep would redo the transcode on every start; the catch marks it Failed.
            if (!result.IsSuccess)
                throw new InvalidOperationException(
                    $"Completing video {videoId} was rejected: {string.Join(", ", result.Errors)}");

            logger.LogInformation("Transcoded video {VideoId}", videoId);
        }
        finally
        {
            DeleteWorkDir(workDir);
        }
    }

    // IBus publishes straight to the broker, outside the outbox the scoped IPublishEndpoint would stage it in:
    // progress is fleeting, a lost update is superseded by the next one, and Ready / Failed still go through the outbox.
    private async Task PublishProgressAsync(Guid videoId, int percent, CancellationToken ct)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(ProgressPublishTimeout);

            await bus.Publish(new VideoTranscodingProgressed(videoId, percent), timeout.Token);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Best effort: the transcode goes on without the update.
            logger.LogWarning(ex, "Could not publish the progress of video {VideoId}", videoId);
        }
    }

    // Best effort: a cleanup error must not hide the job's own outcome.
    private void DeleteWorkDir(string workDir)
    {
        try
        {
            Directory.Delete(workDir, recursive: true);
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Could not delete transcoding directory {WorkDir}", workDir);
        }
    }

    private async Task MarkFailedAsync(Guid videoId, CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var result = await mediator.Send(new FailTranscodingCommand(videoId), ct);
            if (!result.IsSuccess)
                logger.LogWarning("Marking video {VideoId} failed was rejected. Errors: {@Errors}", videoId, result.Errors);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Left Processing: the next start re-queues it.
            logger.LogError(ex, "Could not mark video {VideoId} as failed", videoId);
        }
    }
}
