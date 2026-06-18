using System.Text;

namespace MKVtoM4vBatchConvert.Services;

/// <summary>
/// Makes file and folder names safe to create on Windows by replacing
/// characters, trailing characters, and reserved names that the OS rejects.
/// ffmpeg surfaces such paths only as the opaque
/// "Error opening output files: Invalid argument", so we clean them up front.
/// </summary>
public static class PathSanitizer
{
    private static readonly char[] IllegalChars =
        { '<', '>', ':', '"', '|', '?', '*' };

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Sanitizes a single file or directory name (must not contain separators).
    /// Illegal and control characters become '_', trailing spaces/dots are
    /// removed (Windows strips them silently and that can break file opens),
    /// and reserved device names are prefixed.
    /// </summary>
    public static string SanitizeComponent(string component)
    {
        if (string.IsNullOrEmpty(component) || component == "." || component == "..")
        {
            return component;
        }

        var sb = new StringBuilder(component.Length);
        foreach (var ch in component)
        {
            sb.Append(ch < 32 || Array.IndexOf(IllegalChars, ch) >= 0 ? '_' : ch);
        }

        var cleaned = sb.ToString().TrimEnd(' ', '.');
        if (cleaned.Length == 0)
        {
            return "_";
        }

        var withoutExt = Path.GetFileNameWithoutExtension(cleaned);
        if (ReservedNames.Contains(withoutExt))
        {
            cleaned = "_" + cleaned;
        }

        return cleaned;
    }

    /// <summary>
    /// Sanitizes a relative path by cleaning each directory/file segment while
    /// preserving the directory structure.
    /// </summary>
    public static string SanitizeRelativePath(string relativePath)
    {
        var segments = relativePath.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.None);

        for (var i = 0; i < segments.Length; i++)
        {
            segments[i] = SanitizeComponent(segments[i]);
        }

        return string.Join(Path.DirectorySeparatorChar, segments);
    }
}
