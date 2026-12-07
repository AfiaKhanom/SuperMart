using System.Collections.Generic;
using Nop.Core.Configuration;

namespace Kivvi.Plugin.Misc.Opc;

public class OpcSettings : ISettings
{
    public OpcSettings()
    {
        SaveBillingAddressOnChangeFields = new List<string>();
        SaveShippingAddressOnChangeFields = new List<string>();
        UpdateShippingMethodsOnChangeShippingAddressFields = new List<string>();
        UpdatePaymentMethodsOnChangeBillingAddressFields = new List<string>();
        UpdatePaymentMethodsOnChangeShippingAddressFields = new List<string>();
    }

    #region General

    public bool EnableOnePageCheckout { get; set; }

    public bool BypassShoppingCartPage { get; set; }

    public bool ShowShoppingCartInCheckout { get; set; }

    public bool ShowDiscountBoxInCheckout { get; set; }

    public bool ShowGiftCardBoxInCheckout { get; set; }

    public bool ShowCheckoutAttributesInCheckout { get; set; }

    public bool ShowOrderReviewDataInCheckout { get; set; }

    public bool ShowEstimateShippingInCheckout { get; set; }

    public bool IsShoppingCartEditable { get; set; }

    public bool EnableBuyNowButton { get; set; }

    #endregion

    #region Billing addresses

    public bool PreselectPreviousBillingAddress { get; set; }

    public bool PreselectShipToSameAddress { get; set; }

    public int DefaultBillingAddressCountryId { get; set; }

    /// <summary>
    /// State / province preselected on a new checkout address (billing and shipping) when the
    /// address has none yet; 0 keeps the first entry of the list
    /// </summary>
    public int DefaultStateProvinceId { get; set; }

    public List<string> SaveBillingAddressOnChangeFields { get; set; }

    #endregion

    #region Shipping addresses

    public bool PreselectPreviousShippingAddress { get; set; }

    public int DefaultShippingAddressCountryId { get; set; }

    public List<string> SaveShippingAddressOnChangeFields { get; set; }

    #endregion

    #region Shipping methods

    public List<string> UpdateShippingMethodsOnChangeShippingAddressFields { get; set; }

    /// <summary>
    /// Comma-separated state / province names (or abbreviations) that count as the inside zone.
    /// When the checkout address is in one of them the inside-zone shipping method is preselected,
    /// otherwise the outside-zone one. Empty switches the rule off.
    /// </summary>
    public string InsideZoneStateProvinceNames { get; set; } = OpcDefaults.InsideZoneStateProvinceNames;

    /// <summary>
    /// Name of the shipping method preselected for an address inside the zone; empty keeps the default selection
    /// </summary>
    public string InsideZoneShippingMethodName { get; set; } = OpcDefaults.InsideZoneShippingMethodName;

    /// <summary>
    /// Name of the shipping method preselected for an address outside the zone; empty keeps the default selection
    /// </summary>
    public string OutsideZoneShippingMethodName { get; set; } = OpcDefaults.OutsideZoneShippingMethodName;

    #endregion

    #region Payment methods

    public List<string> UpdatePaymentMethodsOnChangeBillingAddressFields { get; set; }

    public List<string> UpdatePaymentMethodsOnChangeShippingAddressFields { get; set; }

    #endregion
}