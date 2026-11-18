using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Mvc.Razor;
using Nop.Core.Configuration;
using Nop.Core.Infrastructure;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Infrastructure;

public class PluginNopStartup : INopStartup
{
    /// <summary>
    /// Sits between nopCommerce's static files (NopStaticFilesStartup, Order 99) and routing
    /// (NopRoutingStartup, Order 400).
    ///
    /// Running after static files is the point: an already-generated copy is served by the static
    /// pipeline and never touches plugin code. Running before routing keeps image requests out of the
    /// MVC pipeline entirely.
    ///
    /// This plugin overrides no core service, so it has no reason to use the 3000+ range the
    /// service-override skill reserves for DI overrides.
    /// </summary>
    public int Order => 150;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IWebpImageService, WebpImageService>();

        //registered here rather than alongside the IPictureService override, because that
        //registration is skipped under Azure blob storage and the admin page would then fail to
        //resolve this
        services.AddScoped<IPictureConversionService, PictureConversionService>();

        services.Configure<RazorViewEngineOptions>(options =>
        {
            options.ViewLocationExpanders.Add(new ViewLocationExpander());
        });
    }

    public void Configure(IApplicationBuilder application)
    {
        //the middleware checks the setting itself on every request, so it can be left in the pipeline
        //while the feature is switched off - toggling the setting must not need an app restart
        application.UseMiddleware<WebpImageMiddleware>();
    }
}
