using System.Threading.Tasks;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Services;

public interface IWebpImageService
{
    /// <summary>
    /// Turn a thumbnail url into the url of its WebP copy, or null when this image must not be
    /// converted (wrong format, excluded, or the plugin is off).
    /// </summary>
    string GetWebpUrl(string thumbUrl);

    /// <summary>
    /// Produce the WebP copy for a requested cache file name if it does not exist yet.
    /// Returns the local path of the copy, or null when it could not or must not be produced -
    /// callers answer 404 in that case so the browser falls back to the original.
    /// </summary>
    Task<string> EnsureWebpFileAsync(string webpFileName);

    /// <summary>
    /// Build WebP copies for thumbnails that do not have one yet.
    /// </summary>
    Task<(int converted, int skipped, int failed, long bytesSaved)> PreGenerateAsync(int batchSize);

    /// <summary>
    /// Delete every cached WebP copy
    /// </summary>
    int ClearCache();

    /// <summary>
    /// Delete the cached copies belonging to one picture, used when its image changes
    /// </summary>
    int ClearCacheForPicture(int pictureId);

    /// <summary>
    /// Number of cached copies and the bytes they occupy
    /// </summary>
    (int fileCount, long bytes) GetCacheStatistics();
}
