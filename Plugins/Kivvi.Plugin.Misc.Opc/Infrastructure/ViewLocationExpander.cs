using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Razor;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;
public class ViewLocationExpander : IViewLocationExpander
{
    private const string THEME_KEY = "nop.themename";

    public void PopulateValues(ViewLocationExpanderContext context)
    {

    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        if (context.AreaName == "Admin")
        {
            viewLocations = new[] {
                $"/Plugins/Kivvi.Plugin.Misc.Opc/Areas/Admin/Views/Shared/{{0}}.cshtml",
                $"/Plugins/Kivvi.Plugin.Misc.Opc/Areas/Admin/Views/{{1}}/{{0}}.cshtml"
            }.Concat(viewLocations);
        }
        else
        {
            viewLocations = new[] {
                $"/Plugins/Kivvi.Plugin.Misc.Opc/Views/Shared/{{0}}.cshtml",
                $"/Plugins/Kivvi.Plugin.Misc.Opc/Views/{{1}}/{{0}}.cshtml"
            }.Concat(viewLocations);

            if (context.Values.TryGetValue(THEME_KEY, out string theme))
            {
                viewLocations = new[] {
                        $"/Plugins/Kivvi.Plugin.Misc.Opc/Themes/{theme}/Views/Shared/{{0}}.cshtml",
                        $"/Plugins/Kivvi.Plugin.Misc.Opc/Themes/{theme}/Views/{{1}}/{{0}}.cshtml"
                    }.Concat(viewLocations);
            }
        }

        return viewLocations;
    }
}
