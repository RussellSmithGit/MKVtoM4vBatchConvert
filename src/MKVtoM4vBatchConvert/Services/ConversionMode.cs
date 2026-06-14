namespace MKVtoM4vBatchConvert.Services;

/// <summary>
/// Strategy used to map MKV streams into the M4V (MP4) container.
/// </summary>
public enum ConversionMode
{
    /// <summary>Copy streams when already MP4-compatible, otherwise re-encode.</summary>
    Smart,

    /// <summary>Always re-encode video to H.264 and audio to AAC.</summary>
    AlwaysReencode,

    /// <summary>Only copy streams; fail if they are not MP4-compatible.</summary>
    CopyOnly,
}
