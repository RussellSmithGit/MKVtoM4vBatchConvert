using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using MKVtoM4vBatchConvert.Models;

namespace MKVtoM4vBatchConvert.Services;

/// <summary>
/// Wraps ffprobe/ffmpeg to probe media streams and convert MKV files to M4V.
/// </summary>
public sealed class Converter
{
    private static readonly HashSet<string> Mp4VideoCodecs = new(StringComparer.OrdinalIgnoreCase)
    {
        "h264", "hevc", "mpeg4",
    };

    private static readonly HashSet<string> Mp4AudioCodecs = new(StringComparer.OrdinalIgnoreCase)
    {
        "aac", "ac3", "eac3", "mp3", "alac",
    };

    private readonly string _ffmpegPath;
    private readonly string _ffprobePath;

    public Converter(string ffmpegPath, string ffprobePath)
    {
        _ffmpegPath = ffmpegPath;
        _ffprobePath = ffprobePath;
    }

    /// <summary>
    /// Populates codec and duration information on the job using ffprobe.
    /// </summary>
    public async Task ProbeAsync(ConversionJob job, CancellationToken cancellationToken)
    {
        var args =
            "-v quiet -print_format json -show_format -show_streams " +
            Quote(job.SourcePath);

        var (exitCode, stdout, _) = await RunProcessAsync(
            _ffprobePath, args, null, cancellationToken).ConfigureAwait(false);

        if (exitCode != 0 || string.IsNullOrWhiteSpace(stdout))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(stdout);
            var root = doc.RootElement;

            if (root.TryGetProperty("streams", out var streams))
            {
                foreach (var stream in streams.EnumerateArray())
                {
                    if (!stream.TryGetProperty("codec_type", out var typeProp))
                    {
                        continue;
                    }

                    var type = typeProp.GetString();
                    var codec = stream.TryGetProperty("codec_name", out var c)
                        ? c.GetString()
                        : null;

                    if (type == "video" && job.VideoCodec is null)
                    {
                        job.VideoCodec = codec;
                    }
                    else if (type == "audio" && job.AudioCodec is null)
                    {
                        job.AudioCodec = codec;
                    }
                }
            }

            if (root.TryGetProperty("format", out var format) &&
                format.TryGetProperty("duration", out var durationProp))
            {
                var durationStr = durationProp.GetString();
                if (double.TryParse(durationStr, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out var duration))
                {
                    job.DurationSeconds = duration;
                }
            }
        }
        catch (JsonException)
        {
            // Leave codec info empty; conversion can still proceed by re-encoding.
        }
    }

    /// <summary>
    /// Converts the job's source MKV to its destination M4V path.
    /// </summary>
    /// <param name="progress">Receives a 0-100 percentage for the current file.</param>
    public async Task<bool> ConvertAsync(
        ConversionJob job,
        ConversionMode mode,
        HardwareAccel accel,
        bool overwrite,
        IProgress<int>? progress,
        Action<string>? log,
        CancellationToken cancellationToken,
        int threads = 0)
    {
        if (job.DestinationPath is null)
        {
            job.Status = JobStatus.Failed;
            job.Message = "No destination path.";
            return false;
        }

        if (File.Exists(job.DestinationPath) && !overwrite)
        {
            job.Status = JobStatus.Skipped;
            job.Message = "Destination already exists.";
            return true;
        }

        var destDir = Path.GetDirectoryName(job.DestinationPath);
        if (!string.IsNullOrEmpty(destDir))
        {
            Directory.CreateDirectory(destDir);
        }

        var (compatible, args) = BuildArguments(job, mode, accel, threads);

        if (mode == ConversionMode.CopyOnly && !compatible)
        {
            job.Status = JobStatus.Failed;
            job.Message = $"Streams not MP4-compatible (video: {job.VideoCodec}, audio: {job.AudioCodec}).";
            log?.Invoke($"SKIP (copy-only): {job.RelativePath} - {job.Message}");
            return false;
        }

        // Write to a temp file then move into place so partial files are not left behind.
        var tempPath = job.DestinationPath + ".part";
        SafeDelete(tempPath);

        var fullArgs = $"-hide_banner -y -i {Quote(job.SourcePath)} {args} {Quote(tempPath)}";
        log?.Invoke($"ffmpeg {fullArgs}");

        var errorBuffer = new StringBuilder();
        int exitCode;
        try
        {
            (exitCode, _, _) = await RunProcessAsync(
                _ffmpegPath,
                fullArgs,
                line => HandleFfmpegStderr(line, job, progress, errorBuffer),
                cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            SafeDelete(tempPath);
            job.Status = JobStatus.Cancelled;
            return false;
        }

        if (cancellationToken.IsCancellationRequested)
        {
            SafeDelete(tempPath);
            job.Status = JobStatus.Cancelled;
            return false;
        }

        if (exitCode != 0)
        {
            SafeDelete(tempPath);
            job.Status = JobStatus.Failed;
            job.Message = LastError(errorBuffer);
            log?.Invoke($"FAILED: {job.RelativePath} - {job.Message}");
            return false;
        }

        try
        {
            if (File.Exists(job.DestinationPath))
            {
                File.Delete(job.DestinationPath);
            }

            File.Move(tempPath, job.DestinationPath);
        }
        catch (Exception ex)
        {
            SafeDelete(tempPath);
            job.Status = JobStatus.Failed;
            job.Message = ex.Message;
            return false;
        }

        progress?.Report(100);
        job.Status = JobStatus.Completed;
        job.Message = compatible ? "Copied streams." : "Re-encoded.";
        return true;
    }

    /// <summary>
    /// Builds the ffmpeg stream/codec arguments. Returns whether the chosen
    /// strategy is a pure stream copy.
    /// </summary>
    private static (bool compatible, string args) BuildArguments(
        ConversionJob job, ConversionMode mode, HardwareAccel accel, int threads = 0)
    {
        var videoOk = job.VideoCodec != null && Mp4VideoCodecs.Contains(job.VideoCodec);
        var audioOk = job.AudioCodec == null || Mp4AudioCodecs.Contains(job.AudioCodec);

        // Map first video stream and all audio streams; ignore subtitles/data
        // since not all MKV subtitle formats are valid in MP4.
        const string map = "-map 0:v:0 -map 0:a?";
        const string container = "-movflags +faststart -f mp4";

        string videoArgs;
        string audioArgs;
        bool pureCopy;

        switch (mode)
        {
            case ConversionMode.AlwaysReencode:
                videoArgs = VideoEncodeArgs(accel, threads);
                audioArgs = "-c:a aac -b:a 192k";
                pureCopy = false;
                break;

            case ConversionMode.CopyOnly:
                videoArgs = "-c:v copy";
                audioArgs = "-c:a copy";
                pureCopy = videoOk && audioOk;
                break;

            case ConversionMode.Smart:
            default:
                if (videoOk)
                {
                    videoArgs = "-c:v copy";
                    // HEVC needs the hvc1 tag to play in QuickTime/Apple players.
                    if (string.Equals(job.VideoCodec, "hevc", StringComparison.OrdinalIgnoreCase))
                    {
                        videoArgs += " -tag:v hvc1";
                    }
                }
                else
                {
                    videoArgs = VideoEncodeArgs(accel, threads);
                }

                audioArgs = audioOk ? "-c:a copy" : "-c:a aac -b:a 192k";
                pureCopy = videoOk && audioOk;
                break;
        }

        return (pureCopy, $"{map} {videoArgs} {audioArgs} {container}");
    }

    /// <summary>
    /// Returns the ffmpeg video encoder arguments for the requested accelerator
    /// when re-encoding to H.264. Quality targets are tuned to be visually
    /// comparable across encoders. <paramref name="threads"/> (when &gt; 0) limits
    /// CPU encoding threads; it is ignored by the GPU encoders.
    /// </summary>
    private static string VideoEncodeArgs(HardwareAccel accel, int threads = 0) => accel switch
    {
        HardwareAccel.Nvidia =>
            "-c:v h264_nvenc -preset p5 -rc vbr -cq 21 -b:v 0 -pix_fmt yuv420p",
        HardwareAccel.IntelQsv =>
            "-c:v h264_qsv -global_quality 21 -preset medium -pix_fmt nv12",
        _ =>
            "-c:v libx264 -preset medium -crf 20 -pix_fmt yuv420p"
            + (threads > 0 ? $" -threads {threads}" : string.Empty),
    };

    private static void HandleFfmpegStderr(
        string line,
        ConversionJob job,
        IProgress<int>? progress,
        StringBuilder errorBuffer)
    {
        errorBuffer.AppendLine(line);
        if (errorBuffer.Length > 8192)
        {
            errorBuffer.Remove(0, errorBuffer.Length - 8192);
        }

        if (progress is null || job.DurationSeconds <= 0)
        {
            return;
        }

        // ffmpeg progress lines look like: "... time=00:01:23.45 ..."
        var idx = line.IndexOf("time=", StringComparison.Ordinal);
        if (idx < 0)
        {
            return;
        }

        var timeStr = line[(idx + 5)..].TrimStart();
        var end = timeStr.IndexOf(' ');
        if (end > 0)
        {
            timeStr = timeStr[..end];
        }

        if (TryParseFfmpegTime(timeStr, out var seconds))
        {
            var percent = (int)Math.Clamp(seconds / job.DurationSeconds * 100.0, 0, 99);
            progress.Report(percent);
        }
    }

    private static bool TryParseFfmpegTime(string value, out double seconds)
    {
        seconds = 0;
        var parts = value.Split(':');
        if (parts.Length != 3)
        {
            return false;
        }

        if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var h) &&
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var m) &&
            double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var s))
        {
            seconds = (h * 3600) + (m * 60) + s;
            return true;
        }

        return false;
    }

    private static string LastError(StringBuilder buffer)
    {
        var lines = buffer.ToString()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Walk back to the last meaningful diagnostic, skipping the generic
        // trailing "Conversion failed!" summary ffmpeg prints after the real
        // error line.
        for (var i = lines.Length - 1; i >= 0; i--)
        {
            if (!string.Equals(lines[i], "Conversion failed!", StringComparison.OrdinalIgnoreCase))
            {
                return lines[i];
            }
        }

        return "ffmpeg failed.";
    }

    private static async Task<(int exitCode, string stdout, string stderr)> RunProcessAsync(
        string fileName,
        string arguments,
        Action<string>? onStderrLine,
        CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var stdout = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null)
            {
                stdout.AppendLine(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
            {
                onStderrLine?.Invoke(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            throw;
        }

        return (process.ExitCode, stdout.ToString(), string.Empty);
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // Best effort.
        }
    }

    private static void SafeDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best effort.
        }
    }

    private static string Quote(string value) => $"\"{value}\"";
}
