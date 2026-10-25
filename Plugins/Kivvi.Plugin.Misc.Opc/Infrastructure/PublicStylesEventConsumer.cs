using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Themes;
using Nop.Web.Framework.UI;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;

/// <summary>
/// Puts the plugin's storefront stylesheets on every public page:
/// - Contents/css/public.theme-overrides.css: corrections to third-party plugin CSS
/// - Themes/Voyage/Content/css/voyage.storefront.css: Voyage page adjustments, only while the
///   working theme is Voyage
///
/// Separate from <see cref="SiteLoaderEventConsumer"/> on purpose: that one owns the loading
/// indicator, this one owns corrections to vendor CSS. They share a trigger, not a reason to
/// change.
///
/// The stylesheets exist because the SevenSpikes plugin stylesheets live under Nop.Web/Plugins/ and
/// the Voyage theme files are vendor-shipped - both are replaced wholesale on an upgrade, so a fix
/// made there does not survive.
/// </summary>
public class PublicStylesEventConsumer : IConsumer<PageRenderingEvent>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IThemeContext _themeContext;

    #endregion

    #region Ctor

    public PublicStylesEventConsumer(IHttpContextAccessor httpContextAccessor,
        IThemeContext themeContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _themeContext = themeContext;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// The admin area publishes the same event and shares none of this styling
    /// </summary>
    private bool IsAdminPage()
    {
        var path = _httpContextAccessor.HttpContext?.Request?.Path.Value;

        return !string.IsNullOrEmpty(path)
            && path.StartsWith("/admin", StringComparison.InvariantCultureIgnoreCase);
    }

    #endregion

    #region Methods

    public async Task HandleEventAsync(PageRenderingEvent eventMessage)
    {
        if (IsAdminPage() || eventMessage.Helper == null)
            return;

        eventMessage.Helper.AppendCssFileParts(
            "~/Plugins/Kivvi.Plugin.Misc.Opc/Contents/css/public.theme-overrides.css",
            string.Empty, true);

        if (string.Equals(await _themeContext.GetWorkingThemeNameAsync(), OpcDefaults.VoyageThemeName, StringComparison.InvariantCultureIgnoreCase))
        {
            eventMessage.Helper.AppendCssFileParts(
                "~/Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Content/css/voyage.storefront.css",
                string.Empty, true);

            //footer, after jQuery and the SevenSpikes scripts it works with (Cloud Zoom gallery)
            eventMessage.Helper.AppendScriptParts(ResourceLocation.Footer,
                "~/Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Content/js/voyage.storefront.js",
                string.Empty, true);
        }
    }

    #endregion
}
