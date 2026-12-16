using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace LiveLearn.Streaming.Infrastructure.Transcoding;


// Runs ffprobe/ffmpeg from PATH (installed in the service image).
internal sealed class FfmpegTranscoder
{
    public const string MasterPlaylistName = "master.m3u8";

    private static readonly (string Name, int Height, string Bitrate, string MaxRate, string BufSize)[] Renditions =
    [
        ("360p", 360, "800k", "856k", "1200k"),
        ("720p", 720, "2800k", "2996k", "4200k"),
        ("1080p", 1080, "5000k", "5350k", "7500k"),
    ];

    public async Task<VideoProbe> ProbeAsync(string inputPath, CancellationToken ct)
    {
        var output = await RunAsync("ffprobe",
            ["-v", "error", "-show_entries", "format=duration:stream=codec_type", "-of", "json", inputPath], ct);

        using var json = JsonDocument.Parse(output);
        var root = json.RootElement;
        var duration = double.Parse(root.GetProperty("format").GetProperty("duration").GetString()!, CultureInfo.InvariantCulture);
        var codecTypes = root.GetProperty("streams").EnumerateArray()
            .Select(s => s.TryGetProperty("codec_type", out var type) ? type.GetString() : null)
            .ToList();

        if (!codecTypes.Contains("video"))
            throw new InvalidOperationException("The upload has no video stream.");

        return new VideoProbe(TimeSpan.FromSeconds(duration), codecTypes.Contains("audio"));
    }

    // Writes {outputDir}/master.m3u8 and one {rendition}/index.m3u8 with its segments per rendition. Reports the
    // percentage of the input transcoded so far, as ffmpeg's -progress output arrives (about every half second).
    public Task TranscodeToHlsAsync(string inputPath, string outputDir, VideoProbe probe, Func<int, Task> onProgress,
        CancellationToken ct)
    {
        var hasAudio = probe.HasAudio;
        var split = $"[0:v]split={Renditions.Length}" + string.Concat(Renditions.Select((_, i) => $"[s{i}]"));
        var scales = Renditions.Select((r, i) => $"[s{i}]scale=w=-2:h={r.Height}[v{i}]");

        List<string> args = ["-hide_banner", "-nostdin", "-loglevel", "error", "-progress", "pipe:1", "-y", "-i", inputPath,
            "-filter_complex", string.Join(';', [split, .. scales])];

        for (var i = 0; i < Renditions.Length; i++)
        {
            var r = Renditions[i];
            args.AddRange(["-map", $"[v{i}]", $"-c:v:{i}", "libx264", $"-b:v:{i}", r.Bitrate,
                $"-maxrate:v:{i}", r.MaxRate, $"-bufsize:v:{i}", r.BufSize]);
            if (hasAudio) args.AddRange(["-map", "0:a:0"]);
        }

        // Keyframes every 2 s (at 24 fps) and no scene-cut keyframes keep segments aligned across renditions.
        // Browsers only decode 8-bit 4:2:0 H.264, whatever the upload's pixel format.
        args.AddRange(["-preset", "veryfast", "-pix_fmt", "yuv420p", "-g", "48", "-keyint_min", "48", "-sc_threshold", "0"]);
        if (hasAudio) args.AddRange(["-c:a", "aac", "-b:a", "128k", "-ac", "2"]);

        var streamMap = Renditions.Select((r, i) => hasAudio ? $"v:{i},a:{i},name:{r.Name}" : $"v:{i},name:{r.Name}");
        args.AddRange(["-f", "hls", "-hls_time", "6", "-hls_playlist_type", "vod", "-hls_flags", "independent_segments",
            "-hls_segment_filename", Path.Combine(outputDir, "%v", "segment_%03d.ts"),
            "-master_pl_name", MasterPlaylistName,
            "-var_stream_map", string.Join(' ', streamMap),
            Path.Combine(outputDir, "%v", "index.m3u8")]);

        return RunAsync("ffmpeg", args, ct, line => ReportProgressAsync(line, probe.Duration, onProgress));
    }

    // -progress writes key=value lines; out_time_us is the output position in microseconds ("N/A" before the first frame).
    private static Task ReportProgressAsync(string line, TimeSpan duration, Func<int, Task> onProgress)
    {
        const string outTimeKey = "out_time_us=";

        if (duration <= TimeSpan.Zero || !line.StartsWith(outTimeKey, StringComparison.Ordinal)
            || !long.TryParse(line.AsSpan(outTimeKey.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out var outTimeUs))
            return Task.CompletedTask;

        // Plain division: older ffmpeg prints a long.MinValue sentinel there, which TimeSpan.FromMicroseconds rejects.
        var percent = (int)Math.Clamp(outTimeUs / 1_000_000.0 / duration.TotalSeconds * 100, 0, 100);
        return onProgress(percent);
    }

    private static async Task<string> RunAsync(string fileName, IEnumerable<string> args, CancellationToken ct,
        Func<string, Task>? onOutputLine = null)
    {
        var startInfo = new ProcessStartInfo(fileName, args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"{fileName} did not start.");

        // Both pipes are drained concurrently so a full buffer never blocks the process.
        var stdout = onOutputLine is null
            ? process.StandardOutput.ReadToEndAsync(CancellationToken.None)
            : ReadLinesAsync(process.StandardOutput, onOutputLine);
        var stderr = process.StandardError.ReadToEndAsync(CancellationToken.None);

        try
        {
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            // Kill doesn't wait; the caller deletes the files the process is writing.
            await process.WaitForExitAsync(CancellationToken.None);
            throw;
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{fileName} exited with code {process.ExitCode}: {await stderr}");

        return await stdout;
    }

    private static async Task<string> ReadLinesAsync(StreamReader reader, Func<string, Task> onLine)
    {
        // ffmpeg blocks once the pipe is full, so a failing callback must not stop the draining.
        while (await reader.ReadLineAsync(CancellationToken.None) is { } line)
        {
            try
            {
                await onLine(line);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Progress is best effort; the transcode's own outcome comes from the exit code.
            }
        }

        return string.Empty;
    }
}

internal sealed record VideoProbe(TimeSpan Duration, bool HasAudio);
