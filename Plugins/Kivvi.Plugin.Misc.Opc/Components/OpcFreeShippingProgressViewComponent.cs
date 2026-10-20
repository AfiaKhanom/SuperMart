using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;
using Kivvi.Plugin.Misc.Opc.Models;

namespace Kivvi.Plugin.Misc.Opc.Components;

/// <summary>
/// Renders the "add X more to get free delivery" progress strip on the one page checkout.
/// The threshold is the core "free shipping over X" setting, so the strip can never disagree
/// with the shipping cost the customer is actually charged.
/// </summary>
public class OpcFreeShippingProgressViewComponent : NopViewComponent
{
    #region Fields

    private readonly ICurrencyService _currencyService;
    private readonly IOrderTotalCalculationService _orderTotalCalculationService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;
    private readonly ShippingSettings _shippingSettings;

    #endregion Fields

    #region Ctor

    public OpcFreeShippingProgressViewComponent(ICurrencyService currencyService,
        IOrderTotalCalculationService orderTotalCalculationService,
        IPriceFormatter priceFormatter,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ShippingSettings shippingSettings)
    {
        _currencyService = currencyService;
        _orderTotalCalculationService = orderTotalCalculationService;
        _priceFormatter = priceFormatter;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
        _shippingSettings = shippingSettings;
    }

    #endregion Ctor

    #region Methods

    public async Task<IViewComponentResult> InvokeAsync()
    {
        //the strip only makes sense when the "free shipping over X" threshold is in play
        if (!_shippingSettings.FreeShippingOverXEnabled || _shippingSettings.FreeShippingOverXValue <= decimal.Zero)
            return Content(string.Empty);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        if (cart.Count == 0)
            return Content(string.Empty);

        if (!await _shoppingCartService.ShoppingCartRequiresShippingAsync(cart))
            return Content(string.Empty);

        //subtotal after discounts, on the same tax basis the core threshold check uses
        var (_, _, _, subTotalWithDiscount, _) = await _orderTotalCalculationService
            .GetShoppingCartSubTotalAsync(cart, _shippingSettings.FreeShippingOverXIncludingTax);

        var threshold = _shippingSettings.FreeShippingOverXValue;

        //core uses a strict comparison, mirror it so the strip and the charged rate agree
        var qualifiedByThreshold = subTotalWithDiscount > threshold;

        //free shipping granted by a customer role or by every item being free-shipping:
        //showing a progress strip there would be a lie
        if (!qualifiedByThreshold && await _orderTotalCalculationService.IsFreeShippingAsync(cart, subTotalWithDiscount))
            return Content(string.Empty);

        var remaining = Math.Max(decimal.Zero, threshold - subTotalWithDiscount);
        var percentage = qualifiedByThreshold
            ? 100
            : (int)Math.Min(100m, Math.Round(subTotalWithDiscount / threshold * 100m, MidpointRounding.AwayFromZero));

        var currency = await _workContext.GetWorkingCurrencyAsync();

        var model = new FreeShippingProgressModel
        {
            Display = true,
            IsQualified = qualifiedByThreshold,
            ProgressPercentage = Math.Max(0, percentage),
            FormattedRemaining = await _priceFormatter.FormatPriceAsync(
                await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(remaining, currency)),
            FormattedThreshold = await _priceFormatter.FormatPriceAsync(
                await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(threshold, currency)),
            ShopNowUrl = Url.RouteUrl("Homepage")
        };

        return View(model);
    }

    #endregion Methods
}
