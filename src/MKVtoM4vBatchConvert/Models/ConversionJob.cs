namespace MKVtoM4vBatchConvert.Models;

/// <summary>
/// Status of a single file in the batch.
/// </summary>
public enum JobStatus
{
    Pending,
    Probing,
    Converting,
    Completed,
    Skipped,
    Failed,
    Cancelled
}

/// <summary>
/// Represents one MKV file queued for conversion to M4V.
/// </summary>
public sealed class ConversionJob
{
    public ConversionJob(string sourcePath, string relativePath)
    {
        SourcePath = sourcePath;
        RelativePath = relativePath;
    }

    /// <summary>Absolute path of the source .mkv file.</summary>
    public string SourcePath { get; }

    /// <summary>Path of the source relative to the chosen source root.</summary>
    public string RelativePath { get; }

    /// <summary>Absolute path the .m4v file will be (or was) written to.</summary>
    public string? DestinationPath { get; set; }

    public string? VideoCodec { get; set; }

    public string? AudioCodec { get; set; }

    /// <summary>Total media duration in seconds, used for progress reporting.</summary>
    public double DurationSeconds { get; set; }

    public long SizeBytes { get; set; }

    public JobStatus Status { get; set; } = JobStatus.Pending;

    /// <summary>Current conversion progress (0-100), used for the in-grid bar.</summary>
    public int Progress { get; set; }

    public string? Message { get; set; }
}
