using Nop.Core;

namespace Nop.Plugin.Shipping.FixedByWeightByTotal.Domain;

/// <summary>
/// Represents a shipping method to state/province mapping record
/// </summary>
public class ShippingMethodStateRecord : BaseEntity
{
    /// <summary>
    /// Gets or sets the shipping method identifier (core ShippingMethod.Id)
    /// </summary>
    public int ShippingMethodId { get; set; }

    /// <summary>
    /// Gets or sets the state/province identifier
    /// </summary>
    public int StateProvinceId { get; set; }
}
