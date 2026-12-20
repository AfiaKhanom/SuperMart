using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;

namespace SuperMart.Plugin.Misc.VendorFixes.Infrastructure;

/// <summary>
/// Registers the plugin's view override
/// </summary>
public class NopStartup : INopStartup
{
    /// <summary>
    /// After core's theme view expander (1000), so the plugin's view is searched first
    /// </summary>
    public int Order => 3000;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RazorViewEngineOptions>(options =>
        {
            options.ViewLocationExpanders.Add(new ViewLocationExpander());
        });
    }

    public void Configure(IApplicationBuilder application)
    {
    }
}
