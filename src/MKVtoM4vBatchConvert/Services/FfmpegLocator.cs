using System.Diagnostics;

namespace MKVtoM4vBatchConvert.Services;

/// <summary>
/// Locates ffmpeg.exe / ffprobe.exe on the system (PATH, common install
/// locations, or next to the application).
/// </summary>
public static class FfmpegLocator
{
    private static readonly string[] CommonDirectories =
    {
        @"C:\ffmpeg\bin",
        @"C:\Program Files\ffmpeg\bin",
        @"C:\Program Files (x86)\ffmpeg\bin",
    };

    /// <summary>
    /// Attempts to find ffmpeg.exe. Returns the full path or null if not found.
    /// </summary>
    public static string? FindFfmpeg() => Find("ffmpeg.exe");

    /// <summary>
    /// Given a path to ffmpeg.exe, returns the sibling ffprobe.exe path if it
    /// exists, otherwise tries to locate ffprobe independently.
    /// </summary>
    public static string? FindFfprobe(string? ffmpegPath)
    {
        if (!string.IsNullOrWhiteSpace(ffmpegPath))
        {
            var dir = Path.GetDirectoryName(ffmpegPath);
            if (dir != null)
            {
                var sibling = Path.Combine(dir, "ffprobe.exe");
                if (File.Exists(sibling))
                {
                    return sibling;
                }
            }
        }

        return Find("ffprobe.exe");
    }

    /// <summary>
    /// Validates that the given executable runs and reports a version.
    /// </summary>
    public static bool IsValidExecutable(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = path,
                Arguments = "-version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                return false;
            }

            process.WaitForExit(5000);
            return process.HasExited && process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static string? Find(string exeName)
    {
        // 1. Next to the running application.
        var appDir = AppContext.BaseDirectory;
        var local = Path.Combine(appDir, exeName);
        if (File.Exists(local))
        {
            return local;
        }

        // 2. On the PATH.
        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), exeName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            catch
            {
                // Ignore malformed PATH entries.
            }
        }

        // 3. Common install directories.
        foreach (var dir in CommonDirectories)
        {
            var candidate = Path.Combine(dir, exeName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
