using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Shipping.FixedByWeightByTotal.Models;

/// <summary>
/// Represents a model for shipping method state restrictions
/// </summary>
public record ShippingMethodStateRestrictionsModel : BaseNopModel
{
    public ShippingMethodStateRestrictionsModel()
    {
        AvailableStates = new List<SelectListItem>();
        SelectedStateIds = new List<int>();
    }

    /// <summary>
    /// Gets or sets the shipping method identifier
    /// </summary>
    public int ShippingMethodId { get; set; }

    /// <summary>
    /// Gets or sets the shipping method name
    /// </summary>
    [NopResourceDisplayName("Plugins.Shipping.FixedByWeightByTotal.Fields.ShippingMethod")]
    public string ShippingMethodName { get; set; }

    /// <summary>
    /// Gets or sets the selected state/province identifiers
    /// </summary>
    [NopResourceDisplayName("Plugins.Shipping.FixedByWeightByTotal.AllowedStates")]
    public IList<int> SelectedStateIds { get; set; }

    /// <summary>
    /// Gets or sets the available states/provinces
    /// </summary>
    public IList<SelectListItem> AvailableStates { get; set; }
}
