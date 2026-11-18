using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Configuration;
using Nop.Core.Infrastructure;
using Nop.Services.Media;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Infrastructure;

/// <summary>
/// Registers the upload-time conversion override.
///
/// Separate from <see cref="PluginNopStartup"/> because the two need different positions. That one
/// sits at Order 150 so its middleware lands between static files and routing; this one must run
/// *after* Nop.Web.Framework's own NopStartup (Order 2000), which is where IPictureService is
/// registered - the last registration wins, so anything lower would be overwritten by core.
/// </summary>
public class PictureServiceStartup : INopStartup
{
    public int Order => 3000;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        var appSettings = Singleton<AppSettings>.Instance;

        //with Azure blob storage on, core registers AzurePictureService instead. Subclassing
        //PictureService here would silently replace the Azure storage path with the local one, which
        //would move where images are written. Leave core's choice alone.
        if (appSettings?.Get<AzureBlobConfig>().Enabled == true)
            return;

        services.AddScoped<IPictureService, OverridenPictureService>();
    }

    public void Configure(IApplicationBuilder application)
    {
    }
}
