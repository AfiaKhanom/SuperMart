using Kivvi.Plugin.Misc.Opc.Controllers;
using Kivvi.Plugin.Misc.Opc.Factories;
using Kivvi.Plugin.Misc.Opc.Filters;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Web.Controllers;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;

public class PluginStartup : INopStartup
{
    public int Order => 11;

    public void Configure(IApplicationBuilder application)
    {

    }

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RazorViewEngineOptions>(options =>
        {
            options.ViewLocationExpanders.Add(new ViewLocationExpander());
        });
        //after core's theme expander, see FooterViewLocationExpander
        services.PostConfigure<RazorViewEngineOptions>(options =>
        {
            options.ViewLocationExpanders.Add(new FooterViewLocationExpander());
        });
        services.AddScoped<IOpcModelFactory, OpcModelFactory>();

        // Register override for the public ShoppingCartController (ensure correct namespace is used)
        services.AddScoped<ShoppingCartController, OverrideShoppingCartController>();

        services.AddMvc(configure =>
        {
            configure.Filters.Add<OpcActionFilter>();
        });
    }
}