namespace Kivvi.Plugin.Misc.Opc;

public class OpcDefaults
{
    public static string BillingAddressSessionKey => "OpcBillingAddress";
    public static string ShippingAddressSessionKey => "OpcShippingAddress";

    /// <summary>
    /// Route registered by <see cref="Infrastructure.RouteProvider"/> for the one page checkout
    /// ("order/checkout"). Anything inside the plugin that wants to send a customer to checkout
    /// redirects here rather than to the core "Checkout" route, which only bounces back through
    /// <see cref="Filters.OpcActionFilter"/> and costs an extra round trip.
    /// </summary>
    public static string OnePageCheckoutRouteName => "Opc";

    /// <summary>
    /// Number of tags shown in the "Popular tags" sidebar card, applied to
    /// CatalogSettings.NumberOfProductTags
    /// </summary>
    public static int PopularProductTagsCount => 10;

    #region Site-wide loading indicator

    /// <summary>
    /// Nothing is rendered for this long after a trigger, so fast requests never flash an indicator
    /// </summary>
    public static int LoaderShowDelayMs => 250;

    /// <summary>
    /// Once shown, an indicator stays at least this long so it cannot strobe
    /// </summary>
    public static int LoaderMinVisibleMs => 400;

    /// <summary>
    /// A request that never answers must not leave the store unusable
    /// </summary>
    public static int LoaderSafetyTimeoutMs => 30000;

    /// <summary>
    /// Ajax urls that show no indicator at all
    /// </summary>
    public static string[] LoaderIgnoredUrlFragments => new string[] { };

    /// <summary>
    /// Ajax urls that raise the blocking overlay instead of the progress bar. "addproducttocart"
    /// also matches the buy-now route "addproducttocartcheckout".
    /// </summary>
    public static string[] LoaderBlockingUrlFragments => new[] { "addproducttocart" };

    /// <summary>
    /// Handled on its own: the overlay opens on the button click and is only dismissed when the
    /// response comes back without a redirect url
    /// </summary>
    public static string LoaderConfirmOrderUrlFragment => "opc/confirmorder";

    #endregion
}