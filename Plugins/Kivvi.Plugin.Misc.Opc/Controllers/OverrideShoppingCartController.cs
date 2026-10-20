using System.Linq;
using System.Threading.Tasks;
using Kivvi.Plugin.Misc.Opc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Shipping;
using Nop.Core.Infrastructure;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Web.Controllers;
using Nop.Web.Factories;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Models.ShoppingCart;

namespace Kivvi.Plugin.Misc.Opc.Controllers;

/// <summary>
/// Custom ShoppingCart controller to override StartCheckout for OPC
/// </summary>
[AutoValidateAntiforgeryToken]
public partial class OverrideShoppingCartController :ShoppingCartController
{
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly ICustomerService _customerService;
    private readonly IProductService _productService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly OrderSettings _orderSettings;
    private readonly CustomerSettings _customerSettings;
    private readonly OpcSettings _opcSettings;
    private readonly IShoppingCartModelFactory _shoppingCartModelFactory;

    public OverrideShoppingCartController(
        CaptchaSettings captchaSettings,
        CustomerSettings customerSettings,
        IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeParser,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        ICustomerService customerService,
        IDiscountService discountService,
        IDownloadService downloadService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        IHtmlFormatter htmlFormatter,
        ILocalizationService localizationService,
        INopFileProvider fileProvider,
        INopUrlHelper nopUrlHelper,
        INotificationService notificationService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IShippingService shippingService,
        IShoppingCartModelFactory shoppingCartModelFactory,
        IShoppingCartService shoppingCartService,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        ITaxService taxService,
        IUrlRecordService urlRecordService,
        IWebHelper webHelper,
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        MediaSettings mediaSettings,
        OrderSettings orderSettings,
        ShoppingCartSettings shoppingCartSettings,
        ShippingSettings shippingSettings,
        OpcSettings opcSettings)
        : base(captchaSettings,
              customerSettings,
              checkoutAttributeParser,
              checkoutAttributeService,
              currencyService,
              customerActivityService,
              customerService,
              discountService,
              downloadService,
              genericAttributeService,
              giftCardService,
              htmlFormatter,
              localizationService,
              fileProvider,
              nopUrlHelper,
              notificationService,
              permissionService,
              pictureService,
              priceFormatter,
              productAttributeParser,
              productAttributeService,
              productService,
              shippingService,
              shoppingCartModelFactory,
              shoppingCartService,
              staticCacheManager,
              storeContext,
              storeMappingService,
              taxService,
              urlRecordService,
              webHelper,
              workContext,
              workflowMessageService,
              mediaSettings,
              orderSettings,
              shoppingCartSettings,
              shippingSettings)
    {
        _workContext = workContext;
        _storeContext = storeContext;
        _shoppingCartService = shoppingCartService;
        _customerService = customerService;
        _productService = productService;
        _genericAttributeService = genericAttributeService;
        _orderSettings = orderSettings;
        _customerSettings = customerSettings;
        _opcSettings = opcSettings;
        _shoppingCartModelFactory = shoppingCartModelFactory;
    }

    /// <summary>
    /// Override StartCheckout to allow guest customers to proceed directly to OPC checkout page
    /// </summary>
    [HttpPost, ActionName("Cart")]
    [FormValueRequired("checkout")]
    public override async Task<IActionResult> StartCheckout(IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        //validate attributes
        var checkoutAttributes = await _genericAttributeService.GetAttributeAsync<string>(customer,
            NopCustomerDefaults.CheckoutAttributes, store.Id);
        var checkoutAttributeWarnings = await _shoppingCartService.GetShoppingCartWarningsAsync(cart, checkoutAttributes, true);
        if (checkoutAttributeWarnings.Any())
        {
            //something wrong, redisplay the page with warnings
            var model = new ShoppingCartModel();
            model = await _shoppingCartModelFactory.PrepareShoppingCartModelAsync(model, cart, validateCheckoutAttributes: true);
            return View(model);
        }

        var anonymousPermissed = _orderSettings.AnonymousCheckoutAllowed;

        if (anonymousPermissed || !await _customerService.IsGuestAsync(customer))
            return RedirectToRoute("Checkout");

        var cartProductIds = cart.Select(ci => ci.ProductId).ToArray();
        var downloadableProductsRequireRegistration =
            _customerSettings.RequireRegistrationForDownloadableProducts && await _productService.HasAnyDownloadableProductAsync(cartProductIds);

        if (!_orderSettings.AnonymousCheckoutAllowed || downloadableProductsRequireRegistration)
        {
            //verify user identity (it may be facebook login page, or google, or local)
            return Challenge();
        }

        return RedirectToRoute("LoginCheckoutAsGuest", new { returnUrl = Url.RouteUrl("ShoppingCart") });

    }

    public override async Task<IActionResult> Cart()
    {
      if (_opcSettings.BypassShoppingCartPage)
            return RedirectToRoute(OpcDefaults.OnePageCheckoutRouteName);

        if (!await _permissionService.AuthorizeAsync(StandardPermissionProvider.EnableShoppingCart))
            return RedirectToRoute("Homepage");

        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(await _workContext.GetCurrentCustomerAsync(), ShoppingCartType.ShoppingCart, store.Id);
        var model = new ShoppingCartModel();
        model = await _shoppingCartModelFactory.PrepareShoppingCartModelAsync(model, cart);
        return View(model);
    }
}
