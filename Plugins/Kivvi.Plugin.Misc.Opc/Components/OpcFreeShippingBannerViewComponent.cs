using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Shipping;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Web.Framework.Components;
using Kivvi.Plugin.Misc.Opc.Models;

namespace Kivvi.Plugin.Misc.Opc.Components;

/// <summary>
/// Renders the site-wide header strip announcing the free delivery threshold.
/// Reads the same core setting as the checkout progress bar, so the two never disagree.
/// </summary>
public class OpcFreeShippingBannerViewComponent : NopViewComponent
{
    #region Fields

    private readonly ICurrencyService _currencyService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IWorkContext _workContext;
    private readonly ShippingSettings _shippingSettings;

    #endregion Fields

    #region Ctor

    public OpcFreeShippingBannerViewComponent(ICurrencyService currencyService,
        IPriceFormatter priceFormatter,
        IWorkContext workContext,
        ShippingSettings shippingSettings)
    {
        _currencyService = currencyService;
        _priceFormatter = priceFormatter;
        _workContext = workContext;
        _shippingSettings = shippingSettings;
    }

    #endregion Ctor

    #region Methods

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!_shippingSettings.FreeShippingOverXEnabled || _shippingSettings.FreeShippingOverXValue <= decimal.Zero)
            return Content(string.Empty);

        var currency = await _workContext.GetWorkingCurrencyAsync();

        var model = new FreeShippingBannerModel
        {
            Display = true,
            FormattedThreshold = await _priceFormatter.FormatPriceAsync(
                await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(_shippingSettings.FreeShippingOverXValue, currency))
        };

        return View(model);
    }

    #endregion Methods
}
