using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.UI;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;

/// <summary>
/// Puts the site-wide loading indicator on every public page.
///
/// This deliberately does NOT go through a widget zone. An IWidgetPlugin only renders once its
/// system name sits in WidgetSettings.ActiveWidgetSystemNames, and on this store the Opc plugin is
/// not in that list - so a widget-hosted loader renders nothing at all. Switching the plugin on as
/// a widget would also wake its footer, buy-now and cart-qty components site-wide, which is a far
/// bigger change than a spinner. PageRenderingEvent fires from the layout on every page regardless
/// of widget settings, so the indicator is wired here instead and cannot be switched off by
/// accident.
/// </summary>
public class SiteLoaderEventConsumer : IConsumer<PageRenderingEvent>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILocalizationService _localizationService;

    #endregion

    #region Ctor

    public SiteLoaderEventConsumer(IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService)
    {
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// The admin area publishes the same event and has its own #ajaxBusy indicator
    /// </summary>
    private bool IsAdminPage()
    {
        var path = _httpContextAccessor.HttpContext?.Request?.Path.Value;

        return !string.IsNullOrEmpty(path)
            && path.StartsWith("/admin", StringComparison.InvariantCultureIgnoreCase);
    }

    /// <summary>
    /// Locale resources are only applied by the plugin's UpdateAsync, so on a store that has not
    /// been updated yet GetResourceAsync hands back the resource key itself - lowercased, which is
    /// why this compares case-insensitively. Showing "kivvi.opc.loader.loading" to a customer is
    /// worse than plain English, so the key falls through to the default text.
    /// </summary>
    private async Task<string> GetLoaderTextAsync(string key, string fallback)
    {
        var value = await _localizationService.GetResourceAsync(key);

        return string.IsNullOrEmpty(value) || string.Equals(value, key, StringComparison.InvariantCultureIgnoreCase)
            ? fallback
            : value;
    }

    #endregion

    #region Methods

    public async Task HandleEventAsync(PageRenderingEvent eventMessage)
    {
        if (IsAdminPage())
            return;

        var html = eventMessage.Helper;
        if (html == null)
            return;

        html.AppendCssFileParts("~/Plugins/Kivvi.Plugin.Misc.Opc/Contents/css/public.siteloader.css",
            string.Empty, true);

        var settings = JsonSerializer.Serialize(new
        {
            showDelayMs = OpcDefaults.LoaderShowDelayMs,
            minVisibleMs = OpcDefaults.LoaderMinVisibleMs,
            safetyTimeoutMs = OpcDefaults.LoaderSafetyTimeoutMs,
            ignoredUrlFragments = OpcDefaults.LoaderIgnoredUrlFragments,
            blockingUrlFragments = OpcDefaults.LoaderBlockingUrlFragments,
            confirmOrderUrlFragment = OpcDefaults.LoaderConfirmOrderUrlFragment,
            messages = new
            {
                loading = await GetLoaderTextAsync("Kivvi.Opc.Loader.Loading", "Loading..."),
                pleaseWait = await GetLoaderTextAsync("Kivvi.Opc.Loader.PleaseWait", "Please wait..."),
                placingOrder = await GetLoaderTextAsync("Kivvi.Opc.Loader.PlacingOrder",
                    "Processing your order. Please do not close this window."),
                updatingCart = await GetLoaderTextAsync("Kivvi.Opc.Loader.UpdatingCart", "Updating your cart...")
            }
        });

        //head custom parts render before footer scripts, so the script file always finds its
        //configuration already in place
        html.AppendHeadCustomParts($"<script>window.kivviLoaderSettings = {settings};</script>");

        html.AppendScriptParts(ResourceLocation.Footer,
            "~/Plugins/Kivvi.Plugin.Misc.Opc/Contents/js/public.siteloader.js", string.Empty, true);
    }

    #endregion
}
