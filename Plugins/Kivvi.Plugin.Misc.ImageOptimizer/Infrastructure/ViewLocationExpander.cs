using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Razor;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Infrastructure;

/// <summary>
/// Lets the plugin's own views resolve. Kept deliberately narrow - it adds the plugin's folders and
/// replaces nothing, so it cannot capture a core or theme view by accident.
/// </summary>
public class ViewLocationExpander : IViewLocationExpander
{
    public void PopulateValues(ViewLocationExpanderContext context)
    {
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        if (context.AreaName == "Admin")
        {
            return new[]
            {
                $"/Plugins/{ImageOptimizerDefaults.SystemName}/Areas/Admin/Views/{{1}}/{{0}}.cshtml",
                $"/Plugins/{ImageOptimizerDefaults.SystemName}/Areas/Admin/Views/Shared/{{0}}.cshtml"
            }.Concat(viewLocations);
        }

        return new[]
        {
            $"/Plugins/{ImageOptimizerDefaults.SystemName}/Views/Shared/{{0}}.cshtml",
            $"/Plugins/{ImageOptimizerDefaults.SystemName}/Views/{{1}}/{{0}}.cshtml"
        }.Concat(viewLocations);
    }
}
