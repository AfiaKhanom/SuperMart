using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Razor;

namespace Kivvi.Plugin.Misc.Opc.Infrastructure;

/// <summary>
/// Makes the plugin's Voyage footer (Themes/Voyage/Views/Shared/Components/Footer/Default.cshtml) win over
/// Voyage's own footer view.
/// </summary>
/// <remarks>
/// <see cref="ViewLocationExpander"/> is registered before core's ThemeableViewLocationExpander (startup order
/// 11 vs 1000), so core prepends /Themes/{theme}/Views/... in front of the plugin's theme folders and a view the
/// theme also ships is never taken from the plugin. Changing that expander's order would switch every such view
/// at once (FlyoutShoppingCart included), so this one is added last (PostConfigure) and only touches the footer.
/// </remarks>
public class FooterViewLocationExpander : IViewLocationExpander
{
    private const string THEME_KEY = "nop.themename";
    private const string VIEW_NAME = "Components/Footer/Default";
    private const string THEME = "Voyage";

    public void PopulateValues(ViewLocationExpanderContext context)
    {
        //the theme value is set by core's ThemeableViewLocationExpander
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {
        if (context.AreaName is null
            && context.ViewName == VIEW_NAME
            && context.Values.TryGetValue(THEME_KEY, out var theme)
            && theme == THEME)
        {
            return new[] { $"/Plugins/Kivvi.Plugin.Misc.Opc/Themes/{THEME}/Views/Shared/{{0}}.cshtml" }.Concat(viewLocations);
        }

        return viewLocations;
    }
}
