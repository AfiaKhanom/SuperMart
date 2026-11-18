using System.Threading.Tasks;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Services;

/// <summary>
/// Rewrites stored pictures to WebP: the file on disk is replaced and Picture.MimeType is updated, so
/// nopCommerce generates .webp thumbnails from then on.
///
/// This is destructive in a way <see cref="IWebpImageService"/> is not - see the plugin AGENTS.md.
/// </summary>
public interface IPictureConversionService
{
    /// <summary>
    /// Convert a batch of stored pictures to WebP.
    /// </summary>
    Task<PictureConversionResult> ConvertAsync(int batchSize);

    /// <summary>
    /// Put back the pre-conversion files kept by the last conversion, and restore each picture's
    /// original MIME type.
    /// </summary>
    Task<PictureConversionResult> RestoreAsync(int batchSize);

    /// <summary>
    /// How many stored pictures are already WebP, and how many are still convertible
    /// </summary>
    Task<(int total, int alreadyWebp, int convertible)> GetStatisticsAsync();
}

public class PictureConversionResult
{
    public int Converted { get; set; }

    public int Skipped { get; set; }

    public int Failed { get; set; }

    public long BytesSaved { get; set; }

    /// <summary>
    /// True when a run stopped because the batch filled up, so the caller knows to run it again
    /// </summary>
    public bool MoreRemaining { get; set; }
}
