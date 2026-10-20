using Kivvi.Plugin.Misc.Opc.Factories;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Web.Factories;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;

/// <summary>
/// Re-registers the public product model factory with the Kivvi subclass. This is a separate
/// startup from <see cref="PluginStartup"/> because it has to run after Nop.Web's own
/// NopStartup (Order 2002), which registers the core factory - the last registration wins.
/// </summary>
public class ProductModelFactoryStartup : INopStartup
{
    public int Order => 3000;

    public void Configure(IApplicationBuilder application)
    {
    }

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IProductModelFactory, KivviProductModelFactory>();
    }
}
