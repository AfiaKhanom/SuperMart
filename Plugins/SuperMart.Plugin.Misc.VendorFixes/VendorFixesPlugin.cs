using System.Collections.Generic;
using System.Threading.Tasks;
using Nop.Services.Common;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace SuperMart.Plugin.Misc.VendorFixes;

/// <summary>
/// Hosts non-invasive workarounds for bugs in vendor (SevenSpikes) plugins and small storefront tweaks.
/// They are wired by Infrastructure/VendorFixesPageRenderingConsumer and Infrastructure/NopStartup and
/// are active while the plugin is installed. No settings or permissions to install.
/// </summary>
public class VendorFixesPlugin : BasePlugin, IMiscPlugin
{
    #region Fields

    private readonly ILocalizationService _localizationService;

    #endregion

    #region Ctor

    public VendorFixesPlugin(ILocalizationService localizationService)
    {
        _localizationService = localizationService;
    }

    #endregion

    #region Utilities

    private async Task AddOrUpdateResourcesAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.VendorFixes.ProductDetails.Overview"] = "Overview",
            ["Plugins.Misc.VendorFixes.ProductDetails.Specifications"] = "Specifications"
        });
    }

    #endregion

    #region Methods

    public override async Task InstallAsync()
    {
        await AddOrUpdateResourcesAsync();

        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await AddOrUpdateResourcesAsync();

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.VendorFixes");

        await base.UninstallAsync();
    }

    #endregion
}
