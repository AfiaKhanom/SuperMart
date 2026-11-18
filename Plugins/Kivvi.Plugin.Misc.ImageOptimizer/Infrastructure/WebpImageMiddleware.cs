using System;
using System.IO;
using System.Threading.Tasks;
using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Microsoft.AspNetCore.Http;
using Nop.Core.Infrastructure;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Infrastructure;

/// <summary>
/// Answers the first request for a WebP copy that does not exist yet.
///
/// This middleware is registered *after* nopCommerce's static files (NopStaticFilesStartup, Order 99),
/// which is deliberate. StaticFileMiddleware serves a file when it finds one and calls the next
/// middleware when it does not, so a copy that already exists never reaches this code - it is served
/// by the static pipeline with no plugin involvement. Only a cache miss gets this far, which happens
/// once per image and never again.
/// </summary>
public class WebpImageMiddleware
{
    private readonly RequestDelegate _next;

    public WebpImageMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsWebpRequest(context.Request.Path, out var webpFileName))
        {
            await _next(context);
            return;
        }

        //services are scoped, so they are resolved per request rather than captured in the ctor
        var webpImageService = EngineContext.Current.Resolve<IWebpImageService>();

        var filePath = await webpImageService.EnsureWebpFileAsync(webpFileName);

        if (string.IsNullOrEmpty(filePath))
        {
            //the <source> simply fails and the browser uses the <img> fallback, so a miss is a
            //non-event for the customer - never an error page
            await _next(context);
            return;
        }

        context.Response.ContentType = "image/webp";
        context.Response.Headers.CacheControl = $"public, max-age={ImageOptimizerDefaults.CacheMaxAgeSeconds}";

        //no Vary header on purpose. The format is identified by the url, not negotiated, precisely so
        //that a CDN which does not vary its cache on Accept cannot pin one variant for every visitor.
        await context.Response.SendFileAsync(filePath);
    }

    private static bool IsWebpRequest(PathString path, out string webpFileName)
    {
        webpFileName = null;

        if (!path.HasValue)
            return false;

        if (!path.StartsWithSegments(ImageOptimizerDefaults.WebpRequestPath, StringComparison.OrdinalIgnoreCase, out var remaining))
            return false;

        var value = remaining.Value?.TrimStart('/');
        if (string.IsNullOrEmpty(value))
            return false;

        if (!value.EndsWith(ImageOptimizerDefaults.WebpExtension, StringComparison.OrdinalIgnoreCase))
            return false;

        //anything with further path segments is not ours; the service validates the name again
        if (value.Contains('/') || value.Contains('\\'))
            return false;

        webpFileName = value;

        return true;
    }
}
