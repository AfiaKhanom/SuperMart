using Nop.Web.Framework.Models;

namespace Kivvi.Plugin.Misc.Opc.Models;

public partial record FreeShippingProgressModel : BaseNopModel
{
    /// <summary>
    /// Whether the progress strip should be rendered at all
    /// </summary>
    public bool Display { get; set; }

    /// <summary>
    /// Whether the cart already qualifies for free shipping by passing the "free shipping over X" threshold
    /// </summary>
    public bool IsQualified { get; set; }

    /// <summary>
    /// Filled part of the progress track, 0-100
    /// </summary>
    public int ProgressPercentage { get; set; }

    /// <summary>
    /// Amount still missing to reach the threshold, in the customer's working currency, formatted
    /// </summary>
    public string FormattedRemaining { get; set; }

    /// <summary>
    /// The "free shipping over X" threshold, in the customer's working currency, formatted
    /// </summary>
    public string FormattedThreshold { get; set; }

    /// <summary>
    /// Target of the "Shop now" button
    /// </summary>
    public string ShopNowUrl { get; set; }
}
