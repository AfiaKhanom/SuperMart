using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Nop.Services.Events;
using Nop.Web.Framework.Events;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;

/// <summary>
/// Puts Contents/css/public.theme-overrides.css on every public page.
///
/// Separate from <see cref="SiteLoaderEventConsumer"/> on purpose: that one owns the loading
/// indicator, this one owns corrections to third-party plugin CSS. They share a trigger, not a
/// reason to change.
///
/// The stylesheet exists because the SevenSpikes plugin stylesheets live under Nop.Web/Plugins/ and
/// are replaced wholesale on a plugin upgrade, so a fix made there does not survive.
/// </summary>
public class PublicStylesEventConsumer : IConsumer<PageRenderingEvent>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;

    #endregion

    #region Ctor

    public PublicStylesEventConsumer(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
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

    public Task HandleEventAsync(PageRenderingEvent eventMessage)
    {
        if (IsAdminPage())
            return Task.CompletedTask;

        eventMessage.Helper?.AppendCssFileParts(
            "~/Plugins/Kivvi.Plugin.Misc.Opc/Contents/css/public.theme-overrides.css",
            string.Empty, true);

        return Task.CompletedTask;
    }

    #endregion
}
