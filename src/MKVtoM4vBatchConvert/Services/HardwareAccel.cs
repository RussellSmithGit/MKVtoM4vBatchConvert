using System.Diagnostics;
using System.Text;

namespace MKVtoM4vBatchConvert.Services;

/// <summary>
/// Video encoder backend used when a file has to be re-encoded.
/// </summary>
public enum HardwareAccel
{
    /// <summary>CPU encoding with libx264 (always available, slowest).</summary>
    None,

    /// <summary>NVIDIA NVENC (h264_nvenc / hevc_nvenc).</summary>
    Nvidia,

    /// <summary>Intel Quick Sync Video (h264_qsv / hevc_qsv).</summary>
    IntelQsv,
}

/// <summary>
/// Detects which hardware video encoders are actually usable with the given
/// ffmpeg build and the current machine's GPU drivers.
/// </summary>
public static class HardwareDetector
{
    /// <summary>
    /// Returns the set of accelerators that both exist in the ffmpeg build and
    /// pass a tiny functional encode test (so listed-but-broken drivers are
    /// excluded). <see cref="HardwareAccel.None"/> is always included.
    /// </summary>
    public static List<HardwareAccel> Detect(string ffmpegPath)
    {
        var result = new List<HardwareAccel> { HardwareAccel.None };

        if (string.IsNullOrWhiteSpace(ffmpegPath) || !File.Exists(ffmpegPath))
        {
            return result;
        }

        var encoders = ListEncoders(ffmpegPath);

        if (encoders.Contains("h264_nvenc") && CanEncode(ffmpegPath, "h264_nvenc"))
        {
            result.Add(HardwareAccel.Nvidia);
        }

        if (encoders.Contains("h264_qsv") && CanEncode(ffmpegPath, "h264_qsv"))
        {
            result.Add(HardwareAccel.IntelQsv);
        }

        return result;
    }

    public static string DisplayName(HardwareAccel accel) => accel switch
    {
        HardwareAccel.Nvidia => "NVIDIA GPU (NVENC)",
        HardwareAccel.IntelQsv => "Intel GPU (Quick Sync)",
        _ => "CPU (libx264)",
    };

    private static HashSet<string> ListEncoders(string ffmpegPath)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var (exit, stdout, stderr) = Run(ffmpegPath, "-hide_banner -encoders", 8000);
            if (exit != 0)
            {
                return set;
            }

            foreach (var raw in (stdout + stderr).Split('\n'))
            {
                // Lines look like: " V....D h264_nvenc           NVIDIA NVENC ..."
                var line = raw.Trim();
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && parts[0].Length >= 3 && parts[0].StartsWith('V'))
                {
                    set.Add(parts[1]);
                }
            }
        }
        catch
        {
            // Ignore; return whatever we have.
        }

        return set;
    }

    /// <summary>
    /// Runs a fast null-output encode of a synthetic source to confirm the
    /// encoder initialises on this machine.
    /// </summary>
    private static bool CanEncode(string ffmpegPath, string encoder)
    {
        try
        {
            var args =
                "-hide_banner -v error -f lavfi -i testsrc=duration=0.2:size=256x256:rate=10 " +
                $"-c:v {encoder} -f null -";
            var (exit, _, _) = Run(ffmpegPath, args, 15000);
            return exit == 0;
        }
        catch
        {
            return false;
        }
    }

    private static (int exitCode, string stdout, string stderr) Run(
        string fileName, string arguments, int timeoutMs)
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

        using var process = Process.Start(psi);
        if (process == null)
        {
            return (-1, string.Empty, string.Empty);
        }

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();

        if (!process.WaitForExit(timeoutMs))
        {
            try { process.Kill(true); } catch { /* best effort */ }
            return (-1, stdout, stderr);
        }

        return (process.ExitCode, stdout, stderr);
    }
}
