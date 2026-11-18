using System.Threading.Tasks;
using Kivvi.Plugin.Misc.ImageOptimizer.Models;
using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Web.Framework.Components;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Components;

/// <summary>
/// Renders one product image, as a &lt;picture&gt; with a WebP &lt;source&gt; when a copy is
/// available and a plain &lt;img&gt; otherwise.
///
/// Deliberately a view component rather than a partial, so a caller can probe for it with
/// IViewComponentSelector and fall back when this plugin is not installed - the same pattern the
/// Pacific theme already uses for SevenSpikes' LazyLoadImage component. That keeps the theme working
/// unchanged whether the plugin is present, absent or switched off.
/// </summary>
public class KivviPictureViewComponent : NopViewComponent
{
    #region Fields

    private readonly IWebpImageService _webpImageService;

    #endregion

    #region Ctor

    public KivviPictureViewComponent(IWebpImageService webpImageService)
    {
        _webpImageService = webpImageService;
    }

    #endregion

    #region Methods

    public Task<IViewComponentResult> InvokeAsync(string src,
        string alt = null,
        string title = null,
        string cssClass = null,
        string loading = "lazy",
        int? size = null)
    {
        var model = new PictureModel
        {
            Src = src,
            //null when the plugin is off, the format is not convertible, or the picture is excluded;
            //the view then renders a bare <img> and nothing about the page changes
            WebpSrc = _webpImageService.GetWebpUrl(src),
            Alt = alt,
            Title = title,
            CssClass = cssClass,
            Loading = loading,
            Width = size,
            Height = size
        };

        return Task.FromResult<IViewComponentResult>(View(model));
    }

    #endregion
}
