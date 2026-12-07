using Nop.Services.Common;
using Nop.Services.Plugins;

namespace SuperMart.Plugin.Misc.VendorFixes;

/// <summary>
/// Hosts non-invasive workarounds for bugs in vendor (SevenSpikes) plugins.
/// The fixes are wired by Infrastructure/VendorFixesPageRenderingConsumer and are active while the
/// plugin is installed. No settings, resources or permissions to install.
/// </summary>
public class VendorFixesPlugin : BasePlugin, IMiscPlugin
{
}
