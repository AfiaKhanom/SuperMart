using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nop.Services.Events;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.UI;

namespace SuperMart.Plugin.Misc.VendorFixes.Infrastructure;

/// <summary>
/// Adds vendor-fix scripts to the admin pages they repair.
///
/// This deliberately does NOT go through a widget zone: an IWidgetPlugin only renders once its
/// system name is in WidgetSettings.ActiveWidgetSystemNames, which a fresh install does not do.
/// PageRenderingEvent is published by _AdminLayout on every admin page regardless of widget
/// settings. See src/contexts/specs/spc-category-groups-save-fix-spec.md
/// </summary>
public class VendorFixesPageRenderingConsumer : IConsumer<PageRenderingEvent>
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;

    #endregion

    #region Ctor

    public VendorFixesPageRenderingConsumer(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    #endregion

    #region Utilities

    private static bool IsRouteValue(HttpContext httpContext, string key, string expected)
    {
        return string.Equals(httpContext.GetRouteValue(key)?.ToString(), expected,
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSpcCategorySettingsPage(HttpContext httpContext)
    {
        return IsRouteValue(httpContext, "area", VendorFixesDefaults.SpcCategorySettingsArea)
            && IsRouteValue(httpContext, "controller", VendorFixesDefaults.SpcCategorySettingsController)
            && IsRouteValue(httpContext, "action", VendorFixesDefaults.SpcCategorySettingsAction);
    }

    private static bool IsSpcCustomCollectionEditPage(HttpContext httpContext)
    {
        return IsRouteValue(httpContext, "area", VendorFixesDefaults.SpcCategorySettingsArea)
            && IsRouteValue(httpContext, "controller", VendorFixesDefaults.SpcCustomCollectionController)
            && IsRouteValue(httpContext, "action", VendorFixesDefaults.SpcCustomCollectionEditAction);
    }

    private static bool IsProductDetailsPage(HttpContext httpContext)
    {
        return string.IsNullOrEmpty(httpContext.GetRouteValue("area")?.ToString())
            && IsRouteValue(httpContext, "controller", VendorFixesDefaults.ProductDetailsController)
            && IsRouteValue(httpContext, "action", VendorFixesDefaults.ProductDetailsAction);
    }

    #endregion

    #region Methods

    public Task HandleEventAsync(PageRenderingEvent eventMessage)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var html = eventMessage.Helper;
        if (httpContext == null || html == null)
            return Task.CompletedTask;

        if (IsSpcCategorySettingsPage(httpContext) || IsSpcCustomCollectionEditPage(httpContext))
            html.AppendScriptParts(ResourceLocation.Footer, VendorFixesDefaults.SpcCategoryGroupsFixScriptPath,
                string.Empty, true);

        if (IsProductDetailsPage(httpContext))
        {
            html.AppendCssFileParts(VendorFixesDefaults.ProductDetailsHideAttributeTitleCssPath, string.Empty, true);
            html.AppendCssFileParts(VendorFixesDefaults.ProductDetailsUnderSkuCssPath, string.Empty, true);
        }

        return Task.CompletedTask;
    }

    #endregion
}
