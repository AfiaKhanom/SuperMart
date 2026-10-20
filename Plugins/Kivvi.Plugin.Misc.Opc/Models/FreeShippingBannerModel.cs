using Nop.Web.Framework.Models;

namespace Kivvi.Plugin.Misc.Opc.Models;

public partial record FreeShippingBannerModel : BaseNopModel
{
    /// <summary>
    /// Whether the header strip should be rendered at all
    /// </summary>
    public bool Display { get; set; }

    /// <summary>
    /// The "free shipping over X" threshold, in the customer's working currency, formatted
    /// </summary>
    public string FormattedThreshold { get; set; }
}
