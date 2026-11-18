using Nop.Core.Configuration;

namespace Kivvi.Plugin.Misc.ImageOptimizer;

public class ImageOptimizerSettings : ISettings
{
    /// <summary>
    /// Emit &lt;picture&gt; markup and serve WebP. Off by default, so installing the plugin changes
    /// nothing until it is deliberately switched on - and switching it off reverts every image to
    /// plain &lt;img&gt; on the next request, which makes the rollback a checkbox rather than a deploy.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// WebP encoder quality, 1-100. Defaults to 80, matching what core uses when it resizes
    /// (PictureService.ImageResize reads MediaSettings.DefaultImageQuality and falls back to 80).
    /// </summary>
    public int Quality { get; set; }

    /// <summary>
    /// Picture ids never converted, comma separated. Seeded with the store logo: flat colour and
    /// text are where lossy WebP shows worst, and the logo is better fixed by re-uploading a
    /// correctly sized file than by re-encoding a 1442x800 PNG.
    /// </summary>
    public string ExcludedPictureIds { get; set; }

    /// <summary>
    /// Filename fragments never converted, comma separated. Matched case-insensitively against the
    /// source file name.
    /// </summary>
    public string ExcludedFilePatterns { get; set; }

    /// <summary>
    /// Discard a WebP copy that is not smaller than its source. A conversion that does not save
    /// bytes is not a conversion, and keeping it would cost a request for nothing.
    /// </summary>
    public bool SkipIfLarger { get; set; }

    /// <summary>
    /// Files per batch in the pre-generate action, so a large catalogue does not run as one
    /// long request
    /// </summary>
    public int PreGenerateBatchSize { get; set; }

    /// <summary>
    /// Move each pre-conversion original to images/webp-originals instead of leaving it orphaned.
    ///
    /// Defaults to true and should stay that way: converting a source picture is lossy and
    /// irreversible, so this is the only thing that makes a conversion run undoable.
    /// </summary>
    public bool KeepOriginals { get; set; }

    /// <summary>
    /// Convert new uploads to WebP as they arrive, so converted catalogues do not slowly refill with
    /// PNGs. Off by default - it changes what is stored, not just what is served.
    /// </summary>
    public bool ConvertOnUpload { get; set; }
}
