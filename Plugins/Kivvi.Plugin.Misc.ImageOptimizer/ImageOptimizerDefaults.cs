using System;

namespace Kivvi.Plugin.Misc.ImageOptimizer;

public static partial class ImageOptimizerDefaults
{
    /// <summary>
    /// Must match plugin.json SystemName
    /// </summary>
    public static string SystemName => "Kivvi.Plugin.Misc.ImageOptimizer";

    /// <summary>
    /// Url prefix the WebP copies are served from. They live under wwwroot, so once a file has been
    /// generated the static-file middleware serves it and no plugin code runs at all - the middleware
    /// only ever sees the first request for a given image.
    /// </summary>
    public static string WebpRequestPath => "/images/webp-cache";

    /// <summary>
    /// Directory the WebP copies are written to, relative to wwwroot. Nothing outside this directory
    /// is ever written to or deleted by this plugin.
    /// </summary>
    public static string WebpCacheDirectory => @"images\webp-cache";

    /// <summary>
    /// Directory the source thumbnails are read from, relative to wwwroot. This is nopCommerce's own
    /// thumb output (PictureService.GetThumbLocalPathAsync); it is only ever read.
    /// </summary>
    public static string ThumbsDirectory => @"images\thumbs";

    /// <summary>
    /// A WebP copy is named after the whole source file, extension included -
    /// "0001374_busy-book_440.png" becomes "0001374_busy-book_440.png.webp". Replacing the extension
    /// instead would collide whenever a .png and a .jpg thumb share a base name, and would lose the
    /// only record of which source the copy was made from.
    /// </summary>
    public static string WebpExtension => ".webp";

    /// <summary>
    /// Source formats that are worth converting.
    ///
    /// .gif is deliberately absent: SKBitmap.Decode keeps only the first frame, so converting an
    /// animated gif would silently drop the animation. .svg is absent because it is vector - core
    /// skips it for resizing too (PictureService.GetPictureUrlAsync).
    /// </summary>
    public static string[] ConvertibleExtensions => new[] { ".png", ".jpg", ".jpeg", ".bmp" };

    /// <summary>
    /// The same list as <see cref="ConvertibleExtensions"/>, by MIME type, for the source-picture
    /// converter - which works from Picture.MimeType rather than from a file name.
    ///
    /// image/gif and image/svg+xml are absent for the same reasons.
    /// </summary>
    public static string[] ConvertibleMimeTypes => new[] { "image/png", "image/jpeg", "image/jpg", "image/bmp" };

    /// <summary>
    /// Map a kept backup file's extension back to the MIME type it must be restored with
    /// </summary>
    public static string GetMimeTypeFromExtension(string extension)
    {
        return extension switch
        {
            "png" => "image/png",
            "jpg" or "jpeg" => "image/jpeg",
            "bmp" => "image/bmp",
            _ => null
        };
    }

    /// <summary>
    /// Where nopCommerce keeps the stored originals, relative to wwwroot
    /// ("{pictureId:0000000}_0.{extension}", SavePictureInFileAsync)
    /// </summary>
    public static string ImagesDirectory => "images";

    /// <summary>
    /// Pre-conversion originals are moved here rather than deleted. WebP is lossy, so without this a
    /// conversion run could not be undone.
    /// </summary>
    public static string OriginalsBackupDirectory => @"images\webp-originals";

    /// <summary>
    /// Same cache policy the thumbs themselves carry. Safe because the format is identified by the
    /// url, not by a Vary header - see the plugin AGENTS.md for why that distinction matters here.
    /// </summary>
    public static int CacheMaxAgeSeconds => 31536000;

    /// <summary>
    /// Route name of the admin configuration page
    /// </summary>
    public static string ConfigurationRouteName => "Plugin.Misc.ImageOptimizer.Configure";

    #region Localization

    public static string LocaleResourcePrefix => "Plugins.Misc.ImageOptimizer";

    #endregion
}
