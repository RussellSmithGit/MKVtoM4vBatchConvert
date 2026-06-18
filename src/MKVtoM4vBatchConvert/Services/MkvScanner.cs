using MKVtoM4vBatchConvert.Models;

namespace MKVtoM4vBatchConvert.Services;

/// <summary>
/// Recursively scans a source folder for .mkv files and builds the matching
/// destination paths, preserving the relative folder structure and file name.
/// </summary>
public static class MkvScanner
{
    public static IReadOnlyList<ConversionJob> Scan(string sourceRoot, string destinationRoot)
    {
        var jobs = new List<ConversionJob>();

        if (!Directory.Exists(sourceRoot))
        {
            return jobs;
        }

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            MatchCasing = MatchCasing.CaseInsensitive,
        };

        foreach (var file in Directory.EnumerateFiles(sourceRoot, "*.mkv", options))
        {
            var relative = Path.GetRelativePath(sourceRoot, file);
            var relativeM4v = Path.ChangeExtension(relative, ".m4v");

            // Sanitize so characters/names that are illegal on Windows (which
            // ffmpeg reports only as "Invalid argument") don't break the write.
            var safeRelativeM4v = PathSanitizer.SanitizeRelativePath(relativeM4v);
            var destination = Path.Combine(destinationRoot, safeRelativeM4v);

            var job = new ConversionJob(file, relative)
            {
                DestinationPath = destination,
            };

            try
            {
                job.SizeBytes = new FileInfo(file).Length;
            }
            catch
            {
                job.SizeBytes = 0;
            }

            jobs.Add(job);
        }

        return jobs
            .OrderBy(j => j.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
