using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Razor;

namespace SuperMart.Plugin.Misc.VendorFixes.Infrastructure;

/// <summary>
/// Serves the plugin's SKU partial, which adds Overview and Specifications under the SKU
/// </summary>
public class ViewLocationExpander : IViewLocationExpander
{
    public void PopulateValues(ViewLocationExpanderContext context)
    {
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        if (string.IsNullOrEmpty(context.AreaName) && context.ViewName == VendorFixesDefaults.SkuPartialViewName)
            return new[] { VendorFixesDefaults.SkuPartialViewPath }.Concat(viewLocations);

        return viewLocations;
    }
}
