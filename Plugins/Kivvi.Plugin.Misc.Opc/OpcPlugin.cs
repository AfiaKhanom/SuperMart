using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Infrastructure;
using Nop.Web.Framework.Menu; 
using Kivvi.Plugin.Misc.Opc.Components;

namespace Kivvi.Plugin.Misc.Opc;

public class OpcPlugin : BasePlugin,  IAdminMenuPlugin, IMiscPlugin, IWidgetPlugin
{
    #region Fields

    private readonly CatalogSettings _catalogSettings;
    private readonly CustomerSettings _customerSettings;
    private readonly IWebHelper _webHelper;
    private readonly ILocalizationService _localizationService;
    private readonly IPermissionService _permissionService;
    private readonly ISettingService _settingService;
    private readonly IStateProvinceService _stateProvinceService;

    public bool HideInWidgetList => false;

    #endregion

    #region Ctor

    public OpcPlugin(CatalogSettings catalogSettings,
        CustomerSettings customerSettings,
        IWebHelper webHelper,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IStateProvinceService stateProvinceService)
    {
        _catalogSettings = catalogSettings;
        _customerSettings = customerSettings;
        _webHelper = webHelper;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _stateProvinceService = stateProvinceService;
    }

    #endregion

    #region Methods

    public override string GetConfigurationPageUrl()
    {
        return _webHelper.GetStoreLocation() + "Admin/Opc/Configure";
    }

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new OpcSettings
        {
            ShowCheckoutAttributesInCheckout = true,
            ShowDiscountBoxInCheckout = true,
            ShowEstimateShippingInCheckout = true,
            ShowGiftCardBoxInCheckout = true,
            ShowOrderReviewDataInCheckout = true,
            ShowShoppingCartInCheckout = true,
            BypassShoppingCartPage = true,
            EnableOnePageCheckout = true,
            UpdateShippingMethodsOnChangeShippingAddressFields = (await OpcExtension.GetAddressPropertiesAsync(true)).GetValues().ToList(),
            UpdatePaymentMethodsOnChangeBillingAddressFields = (await OpcExtension.GetAddressPropertiesAsync(true)).GetValues().ToList(),
            UpdatePaymentMethodsOnChangeShippingAddressFields = (await OpcExtension.GetAddressPropertiesAsync(true)).GetValues().ToList(),
            SaveBillingAddressOnChangeFields = (await OpcExtension.GetAddressPropertiesAsync(true)).GetValues().ToList(),
            SaveShippingAddressOnChangeFields = (await OpcExtension.GetAddressPropertiesAsync(true)).GetValues().ToList(),
            PreselectPreviousShippingAddress = true,
            PreselectPreviousBillingAddress = true,
            PreselectShipToSameAddress = true
        });

        //without the permission record nobody passes the ManageOpc check, admins included
        await _permissionService.InstallPermissionsAsync(new OpcPermissionProvider());

        //resources were only added by UpdateAsync, so a fresh install showed resource keys
        await AddOrUpdateResourcesAsync();

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<OpcSettings>();

        await _permissionService.UninstallPermissionsAsync(new OpcPermissionProvider());

        await base.UninstallAsync();
    }

    public async Task ManageSiteMapAsync(SiteMapNode rootNode)
    {
        var menuItem = new SiteMapNode()
        {
            Title = await _localizationService.GetResourceAsync("Admin.Kivvi.Opc.Menu.Opc"),
            Visible = true,
            IconClass = "far fa-dot-circle",
        };

        if (await _permissionService.AuthorizeAsync(OpcPermissionProvider.ManageOpc))
        {
            var configItem = new SiteMapNode()
            {
                Title = await _localizationService.GetResourceAsync("Admin.Kivvi.Opc.Menu.Configuration"),
                Url = "~/Admin/Opc/Configure",
                Visible = true,
                IconClass = "far fa-circle",
                SystemName = "Opc.Configuration"
            };
            menuItem.ChildNodes.Add(configItem);
            
            // Add the menu item to the root node
            rootNode.ChildNodes.Add(menuItem);
        }  
    }

    public List<KeyValuePair<string, string>> PluginResouces()
    {
        var list = new Dictionary<string, string>()
        {
            ["Admin.Kivvi.Opc.Menu.Opc"] = "Opc",
            ["Admin.Kivvi.Opc.Menu.Configuration"] = "Configuration",

            ["Admin.Kivvi.Opc.Configuration.Fields.EnableOnePageCheckout"] = "Enable one page checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.EnableOnePageCheckout.Hint"] = "Check to .",
            ["Admin.Kivvi.Opc.Configuration.Fields.EnableBuyNowButton"] = "Enable buy now button",
            ["Admin.Kivvi.Opc.Configuration.Fields.EnableBuyNowButton.Hint"] = "By enabling it customer can directly go to checkout page after click",
            ["Admin.Kivvi.Opc.Configuration.Fields.BypassShoppingCartPage"] = "Bypass shopping cart page",
            ["Admin.Kivvi.Opc.Configuration.Fields.BypassShoppingCartPage.Hint"] = "Check to bypass shopping cart page.",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowShoppingCartInCheckout"] = "Show shopping cart in checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowShoppingCartInCheckout.Hint"] = "Check to show shopping cart in checkout.",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowDiscountBoxInCheckout"] = "Show discount box in checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowDiscountBoxInCheckout.Hint"] = "Check to show discount box in checkout.",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowGiftCardBoxInCheckout"] = "Show gift card box in checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowGiftCardBoxInCheckout.Hint"] = "Check to show gift card box in checkout.",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowCheckoutAttributesInCheckout"] = "Show checkout attributes in checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowCheckoutAttributesInCheckout.Hint"] = "Check to show checkout attributes in checkout.",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowOrderReviewDataInCheckout"] = "Show order review data in checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowOrderReviewDataInCheckout.Hint"] = "Check to show order review data in checkout.",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowEstimateShippingInCheckout"] = "Show estimate shipping in checkout",
            ["Admin.Kivvi.Opc.Configuration.Fields.ShowEstimateShippingInCheckout.Hint"] = "Check to show estimate shipping in checkout.",
            ["Admin.Kivvi.Opc.Configuration.Fields.IsShoppingCartEditable"] = "Allow edit for shoppingcart items",
            ["Admin.Kivvi.Opc.Configuration.Fields.IsShoppingCartEditable.Hint"] = "Check to allow edit for shoppingcart items.",

            ["Admin.Kivvi.Opc.Configuration.Fields.PreselectPreviousBillingAddress"] = "Pre-select previous billing address",
            ["Admin.Kivvi.Opc.Configuration.Fields.PreselectPreviousBillingAddress.Hint"] = "Check to pre-select previous billing address.",
            ["Admin.Kivvi.Opc.Configuration.Fields.PreselectShipToSameAddress"] = "Pre-select ship to same address",
            ["Admin.Kivvi.Opc.Configuration.Fields.PreselectShipToSameAddress.Hint"] = "Check to pre-select ship to same address.",
            ["Admin.Kivvi.Opc.Configuration.Fields.DefaultBillingAddressCountryId"] = "Default billing address country",
            ["Admin.Kivvi.Opc.Configuration.Fields.DefaultBillingAddressCountryId.Hint"] = "Select default billing address country.",
            ["Admin.Kivvi.Opc.Configuration.Fields.DefaultStateProvinceId"] = "Default state / province",
            ["Admin.Kivvi.Opc.Configuration.Fields.DefaultStateProvinceId.Hint"] = "State / province preselected on a new checkout address. The list shows the states of the default billing address country - select and save the country first.",
            ["Admin.Kivvi.Opc.Configuration.Fields.SaveBillingAddressOnChangeFields"] = "Save billing address on change fields",
            ["Admin.Kivvi.Opc.Configuration.Fields.SaveBillingAddressOnChangeFields.Hint"] = "Select the fields in which the billing address will be saved depending on the change.",

            ["Admin.Kivvi.Opc.Configuration.Fields.PreselectPreviousShippingAddress"] = "Pre-select previous shipping address",
            ["Admin.Kivvi.Opc.Configuration.Fields.PreselectPreviousShippingAddress.Hint"] = "Check to pre-select previous shipping address.",
            ["Admin.Kivvi.Opc.Configuration.Fields.DefaultShippingAddressCountryId"] = "Default shipping address country",
            ["Admin.Kivvi.Opc.Configuration.Fields.DefaultShippingAddressCountryId.Hint"] = "Select default shipping address country.",
            ["Admin.Kivvi.Opc.Configuration.Fields.SaveShippingAddressOnChangeFields"] = "Save shipping address on change fields",
            ["Admin.Kivvi.Opc.Configuration.Fields.SaveShippingAddressOnChangeFields.Hint"] = "Select the fields in which the shipping address will be saved depending on the change.",

            ["Admin.Kivvi.Opc.Configuration.Fields.UpdateShippingMethodsOnChangeShippingAddressFields"] = "Update shipping methods on change shipping address fields",
            ["Admin.Kivvi.Opc.Configuration.Fields.UpdateShippingMethodsOnChangeShippingAddressFields.Hint"] = "Select the shipping address fields in which the shipping methods will be updated depending on the change.",

            ["Admin.Kivvi.Opc.Configuration.Fields.UpdatePaymentMethodsOnChangeBillingAddressFields"] = "Update payment methods on change billing address fields",
            ["Admin.Kivvi.Opc.Configuration.Fields.UpdatePaymentMethodsOnChangeBillingAddressFields.Hint"] = "Select the billing address fields in which the payment methods will be updated depending on the change.",
            ["Admin.Kivvi.Opc.Configuration.Fields.UpdatePaymentMethodsOnChangeShippingAddressFields"] = "Update payment methods on change shipping address fields",
            ["Admin.Kivvi.Opc.Configuration.Fields.UpdatePaymentMethodsOnChangeShippingAddressFields.Hint"] = "Select the shipping address fields in which the payment methods will be updated depending on the change.",

            ["Admin.Kivvi.Opc.Configuration"] = "OPC settings",
            ["Admin.Kivvi.Opc.Configuration.SelectCountry"] = "Select country",
            ["Admin.Kivvi.Opc.Configuration.TabTitle.BillingAddress"] = "Billing address",
            ["Admin.Kivvi.Opc.Configuration.TabTitle.ShippingAddress"] = "Shipping address",
            ["Admin.Kivvi.Opc.Configuration.TabTitle.General"] = "General",
            ["Admin.Kivvi.Opc.Configuration.TabTitle.ShippingMethod"] = "Shipping method",
            ["Admin.Kivvi.Opc.Configuration.TabTitle.PaymentMethod"] = "Payment method",

            // Pacific's product gallery asks for Common.Zoom, which nopCommerce does not ship;
            // without it the zoom button's aria-label renders as the literal key
            ["Common.Zoom"] = "Zoom",

            ["Kivvi.Opc.Common.Error"] = "An error occured.",
            ["Kivvi.Opc.Billing.NotSet"] = "Billing address is not set.",
            ["Kivvi.Opc.Shipping.NotSet"] = "Shipping address is not set.",
            ["Kivvi.Opc.ShoppingCart.Item.Error"] = "Items should be positive.",
            ["Kivvi.Opc.ShoppingCart.Empty"] = "Your shopping cart is empty.",
            ["Kivvi.Opc.ShoppingCart.EstimateShipping"] = "Estimate shipping",
            ["Kivvi.Opc.ShoppingCart.EstimateShipping.Country"] = "Country",
            ["Kivvi.Opc.ShoppingCart.EstimateShipping.StateProvince"] = "State / province",
            ["Kivvi.Opc.ShoppingCart.EstimateShipping.ZipPostalCode"] = "Zip / postal code",
            ["Kivvi.Opc.ShoppingCart.EstimateShipping.City"] = "City",
            ["Kivvi.Opc.Checkout.Attribute"] = "Checkout attributes",
            ["Kivvi.Opc.Buttons.BuyNow"] = "Buy Now",
            ["Kivvi.Opc.Address.Fields.FullName"] = "Full name",
            ["Kivvi.Opc.Address.Fields.EmailOptional"] = "Email (optional)",

            ["Kivvi.Opc.Login.WelcomeBack"] = "Welcome Back!",
            ["Kivvi.Opc.Login.WelcomeBackSubtitle"] = "Sign in to your account to continue shopping.",

            ["Kivvi.Opc.PasswordRecovery.EmailPlaceholder"] = "Enter your email address",

            ["Kivvi.Opc.Register.Heading"] = "Create Your Account",
            ["Kivvi.Opc.Register.Subtitle"] = "Join Kivvi and be a part of a happier, smarter playtime for your child.",
            ["Kivvi.Opc.Register.FirstNamePlaceholder"] = "Enter your first name",
            ["Kivvi.Opc.Register.EmailPlaceholder"] = "Enter your email address",
            ["Kivvi.Opc.Register.StreetAddressPlaceholder"] = "Enter your street address",
            ["Kivvi.Opc.Register.SelectCity"] = "Select city",
            ["Kivvi.Opc.Register.PhonePlaceholder"] = "Enter your phone number",
            ["Kivvi.Opc.Register.PasswordPlaceholder"] = "Enter your password",
            ["Kivvi.Opc.Register.HaveAccount"] = "Already have an account?",

            ["Kivvi.Opc.Register.ResultSubtitle"] = "You can now explore our products and enjoy a better experience.",

            ["Kivvi.Opc.Account.Breadcrumb.Home"] = "Home",
            ["Kivvi.Opc.Address.Card.Address"] = "Address",
            ["Kivvi.Opc.Account.Address.Subtitle"] = "Where should we deliver your orders?",
            ["Kivvi.Opc.Account.Orders.Subtitle"] = "View and manage all your orders in one place.",
            ["Kivvi.Opc.Account.Orders.OrderLabel"] = "Order",
            ["Kivvi.Opc.Account.Orders.DetailsHeading"] = "Order details",
            ["Kivvi.Opc.Account.Orders.OrderNumberLabel"] = "Order number",
            ["Kivvi.Opc.Account.Info.PersonalSubtitle"] = "Keep your personal information up to date.",
            ["Kivvi.Opc.Account.Info.CompanySubtitle"] = "Business details we show on your invoices.",
            ["Kivvi.Opc.Account.Info.AddressSubtitle"] = "Where we deliver your orders.",
            ["Kivvi.Opc.Account.Info.OptionsSubtitle"] = "Choose what you hear from us about.",
            ["Kivvi.Opc.Account.Info.PreferencesSubtitle"] = "Set how the store behaves for you.",
            ["Kivvi.Opc.Account.ChangePassword.Subtitle"] = "Pick a strong password to keep your account safe.",
            ["Kivvi.Opc.Account.Reviews.Subtitle"] = "Everything you have told us about the toys you bought.",

            ["Kivvi.Opc.Search.Heading"] = "Find Your Perfect Toy",
            ["Kivvi.Opc.Search.Subtitle"] = "Search by keyword or filter by category to find what you need.",
            ["Kivvi.Opc.Search.KeywordPlaceholder"] = "Enter product name or keyword...",

            ["Kivvi.Opc.FreeShippingProgress.Remaining"] = "Add {0} more to get FREE delivery!",
            ["Kivvi.Opc.FreeShippingProgress.Qualified"] = "🎉Congratulation! You've unlocked FREE delivery!",
            ["Kivvi.Opc.FreeShippingProgress.ShopNow"] = "Shop More",

            ["Kivvi.Opc.FreeShippingBanner.Text"] = "🚚 FREE Delivery Across Bangladesh on Orders Over {0}!",

            ["Kivvi.Opc.Loader.Loading"] = "Loading...",
            ["Kivvi.Opc.Loader.PleaseWait"] = "Please wait...",
            ["Kivvi.Opc.Loader.PlacingOrder"] = "Processing your order. Please do not close this window.",
            ["Kivvi.Opc.Loader.UpdatingCart"] = "Updating your cart...",

            //grouped product details page - title of the associated-products tab that the
            //Pacific theme injects as the first QuickTabs tab
            ["Kivvi.Products.AssociatedProductsTab"] = "Available Options",

            //Voyage footer (Themes/Voyage/Views/Shared/Components/Footer/Default.cshtml)
            ["Kivvi.Opc.Footer.Shop"] = "Shop",
            ["Kivvi.Opc.Footer.Shop.Skincare"] = "Skincare",
            ["Kivvi.Opc.Footer.Shop.Sunscreen"] = "Sunscreen",
            ["Kivvi.Opc.Footer.Shop.HairCare"] = "Hair Care",
            ["Kivvi.Opc.Footer.Shop.Brands"] = "Brands",
            ["Kivvi.Opc.Footer.CustomerCare"] = "Customer Care",
            ["Kivvi.Opc.Footer.CustomerCare.HelpFaqs"] = "Help & FAQs",
            ["Kivvi.Opc.Footer.CustomerCare.Shipping"] = "Shipping & Delivery",
            ["Kivvi.Opc.Footer.CustomerCare.Returns"] = "Returns & Refunds",
            ["Kivvi.Opc.Footer.CustomerCare.ContactUs"] = "Contact Us",
            ["Kivvi.Opc.Footer.FollowUs"] = "Follow Us",
        };

        return list.ToList();
    }
    public Task<IList<string>> GetWidgetZonesAsync()
    {
        return Task.FromResult<IList<string>>(new List<string>
        {
            PublicWidgetZones.ProductBoxAddinfoAfter,
            PublicWidgetZones.ProductDetailsAddInfo,
            PublicWidgetZones.Footer
        });
    }

    public Type GetWidgetViewComponent(string widgetZone)
    {
        if (widgetZone == PublicWidgetZones.ProductBoxAddinfoAfter)
        {
            return typeof(ProductBoxBuyNowViewComponent);
        }
        if (widgetZone == PublicWidgetZones.ProductDetailsAddInfo)
        {
            return typeof(ProductDetailsBuyNowViewComponent);
        }
        return typeof(OpcFooterViewComponent);
    }

    private async Task AddOrUpdateResourcesAsync()
    {
        foreach (var keyValuePair in PluginResouces())
            await _localizationService.AddOrUpdateLocaleResourceAsync(keyValuePair.Key, keyValuePair.Value);
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await AddOrUpdateResourcesAsync();

        //stores installed before the permission was part of InstallAsync have no record;
        //InstallPermissionsAsync skips permissions that already exist
        await _permissionService.InstallPermissionsAsync(new OpcPermissionProvider());

        //SuperMart's default checkout state; only seeded while unset, so an admin choice is kept
        var opcSettings = await _settingService.LoadSettingAsync<OpcSettings>();
        if (opcSettings.DefaultStateProvinceId == 0 &&
            await _stateProvinceService.GetStateProvinceByIdAsync(OpcDefaults.InitialDefaultStateProvinceId) != null)
        {
            opcSettings.DefaultStateProvinceId = OpcDefaults.InitialDefaultStateProvinceId;
            await _settingService.SaveSettingAsync(opcSettings, settings => settings.DefaultStateProvinceId);
        }

        //shipping zone rule (Dhaka = "Inside Dhaka"): written once so it is listed, and editable,
        //under All settings; an existing value - an admin's, empty included - is kept
        if (!await _settingService.SettingExistsAsync(opcSettings, settings => settings.InsideZoneStateProvinceNames))
            await _settingService.SaveSettingAsync(opcSettings, settings => settings.InsideZoneStateProvinceNames);
        if (!await _settingService.SettingExistsAsync(opcSettings, settings => settings.InsideZoneShippingMethodName))
            await _settingService.SaveSettingAsync(opcSettings, settings => settings.InsideZoneShippingMethodName);
        if (!await _settingService.SettingExistsAsync(opcSettings, settings => settings.OutsideZoneShippingMethodName))
            await _settingService.SaveSettingAsync(opcSettings, settings => settings.OutsideZoneShippingMethodName);

        //City and street address are no longer forced on here - the registration card reads
        //CustomerSettings through the model flags, so the admin toggles decide what renders.
        //Country stays off: it is validated but has no input on the card, so its error lands
        //on a field the customer cannot see and registration fails with nothing shown.
        if (_customerSettings.CountryEnabled)
        {
            _customerSettings.CountryEnabled = false;
            await _settingService.SaveSettingAsync(_customerSettings);
        }

        //The popular tags card shows the ten most-used tags. This has to be the setting
        //rather than a Take(10) in the view: the factory picks the top N by product count
        //and only then sorts them by name, so capping the view would yield the first ten
        //alphabetically out of a larger set - not the ten most popular.
        if (_catalogSettings.NumberOfProductTags != OpcDefaults.PopularProductTagsCount)
        {
            _catalogSettings.NumberOfProductTags = OpcDefaults.PopularProductTagsCount;
            await _settingService.SaveSettingAsync(_catalogSettings);
        }

        await base.UpdateAsync(currentVersion, targetVersion);
    }
    #endregion
}