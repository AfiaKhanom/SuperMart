using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Areas.Admin.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.Quality")]
    public int Quality { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.ExcludedPictureIds")]
    public string ExcludedPictureIds { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.ExcludedFilePatterns")]
    public string ExcludedFilePatterns { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.SkipIfLarger")]
    public bool SkipIfLarger { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.PreGenerateBatchSize")]
    public int PreGenerateBatchSize { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.ConvertOnUpload")]
    public bool ConvertOnUpload { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImageOptimizer.Fields.KeepOriginals")]
    public bool KeepOriginals { get; set; }

    /// <summary>
    /// Read-only, shown above the form so the effect of a pre-generate run is visible
    /// </summary>
    public int CachedFileCount { get; set; }

    public long CachedBytes { get; set; }

    /// <summary>
    /// Read-only counts for the source-picture converter
    /// </summary>
    public int TotalPictures { get; set; }

    public int AlreadyWebpPictures { get; set; }

    public int ConvertiblePictures { get; set; }
}
