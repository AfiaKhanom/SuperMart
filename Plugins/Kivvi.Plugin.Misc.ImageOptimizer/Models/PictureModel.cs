namespace Kivvi.Plugin.Misc.ImageOptimizer.Models;

public class PictureModel
{
    /// <summary>
    /// The original thumbnail url, always rendered as the &lt;img&gt; fallback
    /// </summary>
    public string Src { get; set; }

    /// <summary>
    /// Url of the WebP copy, or null when there is not one. Null means the view renders a plain
    /// &lt;img&gt;, so every "do not convert this" decision collapses into this one field.
    /// </summary>
    public string WebpSrc { get; set; }

    public string Alt { get; set; }

    public string Title { get; set; }

    public string CssClass { get; set; }

    /// <summary>
    /// "lazy" or "eager"
    /// </summary>
    public string Loading { get; set; }

    /// <summary>
    /// Intrinsic size, so the browser can reserve the box before the image arrives. Null when the
    /// size is unknown, in which case the attributes are omitted rather than guessed.
    /// </summary>
    public int? Width { get; set; }

    public int? Height { get; set; }
}
