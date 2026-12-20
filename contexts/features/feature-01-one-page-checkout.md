# Feature 01 — One Page Checkout (Opc)

> **Plugin:** `Kivvi.Plugin.Misc.Opc` ("Kivvi One Page Checkout", v4.70.1.16, author Nop-Station Team)
> **Spec:** none — inherited from kivvi.fun, documented from source
> **Status:** Implemented (inherited) + Voyage theme support ([opc-voyage-theme-spec.md](../specs/opc-voyage-theme-spec.md)); Pacific-theme parts inactive on this store
> **Last updated:** 2026-11-14

## What it does

Replaces the nopCommerce multi-step checkout with a single page: billing/shipping address, shipping
method, payment method, cart, discounts, gift cards, checkout attributes and order confirmation all
on `order/checkout`, driven by AJAX. Adds a Buy Now button, a free-delivery progress strip, a
site-wide loading indicator, and several storefront tweaks carried over from the Kivvi store
(simplified customer forms, grouped-product tags, theme CSS fixes).

## How it works

### Extension seams

| Seam | Type | File |
|---|---|---|
| Plugin entry (misc + admin menu + widget) | `OpcPlugin` | [OpcPlugin.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/OpcPlugin.cs) |
| Redirect core checkout to OPC | `OpcActionFilter` (global MVC filter) | [Filters/OpcActionFilter.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Filters/OpcActionFilter.cs) |
| Cart controller override | `OverrideShoppingCartController : ShoppingCartController` | [Controllers/OverrideShoppingCartController.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Controllers/OverrideShoppingCartController.cs) |
| DI registration (Order 11) | `PluginStartup` | [Infrastructure/PluginStartup.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/PluginStartup.cs) |
| Product model factory override (Order 3000, after Nop.Web's 2002) | `ProductModelFactoryStartup` → `KivviProductModelFactory` | [Infrastructure/ProductModelFactoryStartup.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/ProductModelFactoryStartup.cs), [Factories/KivviProductModelFactory.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Factories/KivviProductModelFactory.cs) |
| View lookup | `ViewLocationExpander` | [Infrastructure/ViewLocationExpander.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/ViewLocationExpander.cs) |
| Voyage footer override (added with `PostConfigure`, after core's theme expander) | `FooterViewLocationExpander` | [Infrastructure/FooterViewLocationExpander.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/FooterViewLocationExpander.cs) |
| Routes (Priority 1) | `RouteProvider` | [Infrastructure/RouteProvider.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/RouteProvider.cs) |
| Site loader on every public page | `SiteLoaderEventConsumer : IConsumer<PageRenderingEvent>` | [Infrastructure/SiteLoaderEventConsumer.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/SiteLoaderEventConsumer.cs) |
| Theme CSS fixes on every public page | `PublicStylesEventConsumer : IConsumer<PageRenderingEvent>` | [Infrastructure/PublicStylesEventConsumer.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Infrastructure/PublicStylesEventConsumer.cs) |
| Form model fix-ups | 3 × `IConsumer<ModelReceivedEvent<BaseNopModel>>` | [Services/](../../Plugins/Kivvi.Plugin.Misc.Opc/Services/) |

View lookup order (public): the store theme's own `/Themes/{theme}/Views/...` → plugin
`Themes/{theme}/Views/{1|Shared}` → plugin `Views/{1|Shared}` → core. Core's `ThemeableViewLocationExpander`
is registered after the plugin's (startup order 1000 vs 11), and it puts its folders first. So a plugin
theme view is used only when the theme does **not** ship a view with the same name. The plugin's Voyage
`FlyoutShoppingCart` override is shadowed by Voyage's own for this reason. The footer is the exception:
`FooterViewLocationExpander` runs last and puts the plugin folder first, for `Components/Footer/Default`
on Voyage only. Admin: plugin `Areas/Admin/Views/{1|Shared}` → core.

**Voyage mobile header bar** (≤ 1260px, `voyage.storefront.css`): menu | personal | logo | search | cart.
The four buttons are fixed at 40px, and the logo cell takes the rest. The logo is capped at 34px high, so the
bar stays 60px. The cart count sits at the top-right of the cart icon. Without this, the wide eSuperMart logo
kept its natural width: the menu and personal icons overlapped, search and cart were pushed off screen, and
the cart count dropped below the bar.

**Voyage footer** (`Themes/Voyage/Views/Shared/Components/Footer/Default.cshtml`, styles in
`voyage.storefront.css`, white-text logo at `Themes/Voyage/Content/img/footer-logo.png`). Layout: logo |
Shop | Customer Care | Follow Us on a dark band, with a copyright line underneath. Voyage's newsletter band is
gone on every page.
- **Shop** links to fixed category slugs: `skin-type` ("Skincare"), `sunscreen-sun-protection`,
  `hair-care`, plus the manufacturer list ("Brands").
- **Customer Care** links are topics found by system name:
  - `HelpFaqs` (link hidden until the topic exists)
  - `ShippingInfo`
  - `ReturnsRefunds`, falling back to `ShippingInfo`
  - Contact Us
- **Social:** Instagram and Facebook come from the store information settings. TikTok comes from the setting
  key `supermart.footer.tiktoklink`. A link that is empty is not shown.
- **Labels:** `Kivvi.Opc.Footer.*` resources, added by `UpdateAsync` (plugin version 4.70.1.20).

### Voyage theme views (store theme on SuperMart)

Plugin-hosted under `Themes/Voyage/`, resolved only when the store theme is `Voyage`. The
`.csproj` copies `Themes\Voyage\**` to output. Every other OPC view falls back to the generic
`Views/Opc/*`.

| View / asset | Purpose |
|---|---|
| [Themes/Voyage/Views/Opc/Checkout.cshtml](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Views/Opc/Checkout.cshtml) | Two-column layout (steps on the left, sticky order summary on the right from 1024px). Same element ids and JS `init` calls as the generic view. Loads `opc.voyage.css` instead of `Contents/css/styles.css`, passes `cartQtySelector: '.cart-qty'`, and re-applies Voyage's `li.selected` on `.method-list` after ajax reloads |
| [Themes/Voyage/Views/Opc/OpcShoppingCart.cshtml](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Views/Opc/OpcShoppingCart.cshtml) | Order summary in Voyage markup: cart, checkout attributes, discount box (`#discount-box`), gift card (`#gift-card`), totals |
| [Themes/Voyage/Views/Opc/ShoppingCartItems.cshtml](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Views/Opc/ShoppingCartItems.cshtml) | Voyage `table.cart`; remove and qty call the OPC ajax. Qty buttons are `.opc-qty-button`, not Voyage's `.increase/.decrease` (the theme script binds those) |
| [Themes/Voyage/Views/Shared/Components/FlyoutShoppingCart/Default.cshtml](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Views/Shared/Components/FlyoutShoppingCart/Default.cshtml) | **Copy of the vendor Voyage flyout.** Only change: Checkout links to the `Opc` route when `EnableOnePageCheckout` is on. **Re-diff against `src/Presentation/Nop.Web/Themes/Voyage/Views/Shared/Components/FlyoutShoppingCart/Default.cshtml` on every Voyage upgrade.** |
| [Themes/Voyage/Views/Shared/Components/OpcFooter/Default.cshtml](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Views/Shared/Components/OpcFooter/Default.cshtml) | Footer widget for Voyage: loads `opc.voyage.css` and `public.buynow.js`. Doesn't load generic `styles.css` or `public.cartqty.js`, because Voyage has its own cart steppers |
| `Themes/Voyage/Views/Shared/Components/ProductBoxBuyNow`, `ProductDetailsBuyNow` | Buy Now in Voyage button style. Deliberately without `.product-box-add-to-cart-button` / `.add-to-cart-button`, which theme and ajax-cart scripts bind |
| [Themes/Voyage/Content/css/opc.voyage.css](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Content/css/opc.voyage.css) (+ `.rtl.css`) | Layout, free-shipping strip, estimate shipping, qty stepper, Buy Now. Mirrors Voyage colours and breakpoints (1024 / 1261px) |

The Voyage header mini-cart refresh (`GetFlyOutCart` → `replaceWith`) is safe: SevenSpikes'
flyout module binds its remove handler on `document` (delegated).

### Controllers and models

| Piece | Type | File |
|---|---|---|
| Public checkout controller | `OpcController` | [Controllers/OpcController.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Controllers/OpcController.cs) |
| Admin config controller | `Areas.Admin.Controllers.OpcController` | [Areas/Admin/Controllers/OpcController.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Areas/Admin/Controllers/OpcController.cs) |
| Checkout model factory | `IOpcModelFactory` / `OpcModelFactory` | [Factories/OpcModelFactory.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Factories/OpcModelFactory.cs) |
| Page model | `OpcModel` | [Models/OpcModel.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Models/OpcModel.cs) |
| Settings | `OpcSettings` | [OpcSettings.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/OpcSettings.cs) |
| Constants | `OpcDefaults` | [OpcDefaults.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/OpcDefaults.cs) |
| Permission | `OpcPermissionProvider` | [OpcPermissionProvider.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/OpcPermissionProvider.cs) |

### Routes (`OpcController` actions)

| Route name | URL | Action |
|---|---|---|
| `Opc` (`OpcDefaults.OnePageCheckoutRouteName`) | `order/checkout` | `Checkout` |
| `OpcSetBillingAddress` | `opc/setbillingaddress` | `SetBillingAddress` |
| `OpcEditBillingAddress` / `OpcEditShippingAddress` | `opc/editbillingaddress`, `opc/editshippingaddress` | `GetAddressById` |
| `OpcSetShippingAddress` | `opc/setshippingaddress` | `SetShippingAddress` |
| `OpcUpdateBillingAddress` | `opc/updateaddress` | `UpdateBillingAddress` |
| `OpcUpdateShippingAddress` | `opc/updateshippingaddress` | `UpdateShippingAddress` |
| `OpcLoadShippingMethod` | `opc/loadshippingmethod` | `LoadShippingMethod` |
| `OpcLoadShippingMethodByAddress` | `opc/loadshippingmethodbyaddress` | `LoadShippingMethodByAddress` |
| `OpcLoadShippingMethodByStateProvince` | `opc/loadshippingmethodbystateprovince` | `LoadShippingMethodByStateProvince` |
| `OpcUpdateShippingMethod` | `opc/updateshippingmethod` | `UpdateShippingMethod` |
| `OpcSetPickUpInStore` | `opc/setpickupinstore` | `SetPickUpInStore` |
| `OpcLoadPaymentMethod` | `opc/loadpaymentmethods` | `LoadPaymentMethods` |
| `OpcLoadPaymentMethodsByAddress` | `Opc/GetPaymentMethodsByAddress` | `GetPaymentMethodsByAddress` |
| `OpcUpdatePayment` | `opc/updatepayment` | `UpdatePayment` |
| `OpcLoadPaymentInfo` | `opc/loadpaymentinfo` | `LoadPaymentInfo` |
| `OpcUseRewardPoints` | `opc/userewardpoints` | `UseRewardPoints` |
| `OpcGetEstimateShipping` | `opc/getestimateshipping` | `GetEstimateShipping` |
| `OpcOrderReview` | `opc/orderreview` | `LoadOrderReview` |
| `OpcGetShoppingCartItems` | `opc/getshoppingcartitems` | `GetShoppingCartItems` |
| `OpcUpdateShoppingCartItem` | `opc/updateshoppingcartitem` | `UpdateShoppingCartItem` |
| `OpcDeleteShoppingCartItem` | `opc/deleteshoppingcartitem` | `DeleteShoppingCartItem` |
| `OpcGetFlyOutCart` | `opc/getflyoutcart` | `GetFlyOutCart` |
| `OpcGetFlyingCart` | `opc/getflyingcart` | `GetFlyingCart` |
| `OpcGetCheckoutAttributes` | `opc/loadcheckoutattributes` | `LoadCheckoutAttributes` |
| `OpcLoadOrderTotals` | `opc/getordertotals` | `GetOrderTotals` |
| `OpcFreeShippingProgress` | `opc/getfreeshippingprogress` | `GetFreeShippingProgress` |
| `OpcApplyGiftCard` / `OpcRemoveGiftCard` | `opc/applygiftcard`, `opc/removegiftcardcode` | `ApplyGiftCard`, `RemoveGiftCardCode` |
| `OpcApplyDiscount` / `OpcRemoveDiscount` | `opc/applydiscountcoupon`, `opc/removediscountcoupon` | `ApplyDiscountCoupon`, `RemoveDiscountCoupon` |
| `OpcConfirmOrder` | `Opc/ConfirmOrder` | `ConfirmOrder` |
| `OpcCompleted` | `opc/completed/{orderId?}` | `Completed` |
| `AddProductToCartCheckout-Catalog` | `addproducttocartcheckout/catalog/{productId}/{shoppingCartTypeId}/{quantity}` | `AddProductToCartCheckout_Catalog` |
| `AddProductToCartCheckout-Details` | `addproducttocartcheckout/details/{productId}/{shoppingCartTypeId}` | `AddProductToCartCheckout_Details` |
| _(default route)_ | `Opc/PostProcessPaymentAfterRedirect?orderId=` | `PostProcessPaymentAfterRedirect` |

When `LocalizationSettings.SeoFriendlyUrlsForLanguagesEnabled` is on, all routes except Buy Now get
a `{language}/` prefix bound to the **first** language only.

### View components

| Component | Where it renders | File |
|---|---|---|
| `ProductBoxBuyNowViewComponent` | widget zone `ProductBoxAddinfoAfter` | [Components/ProductBoxBuyNowViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/ProductBoxBuyNowViewComponent.cs) |
| `ProductDetailsBuyNowViewComponent` | widget zone `ProductDetailsAddInfo` | [Components/ProductDetailsBuyNowViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/ProductDetailsBuyNowViewComponent.cs) |
| `OpcFooterViewComponent` (loads `public.buynow.js`, `public.cartqty.js`, `styles.css`) | widget zone `Footer` | [Components/OpcFooterViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/OpcFooterViewComponent.cs) |
| `OpcFreeShippingProgressViewComponent` | `Views/Opc/Checkout.cshtml` | [Components/OpcFreeShippingProgressViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/OpcFreeShippingProgressViewComponent.cs) |
| `OpcEstimateShippingViewComponent` | `Views/Opc/Checkout.cshtml` | [Components/OpcEstimateShippingViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/OpcEstimateShippingViewComponent.cs) |
| `OpcOrderTotalsViewComponent` | `Views/Opc/Checkout.cshtml` | [Components/OpcOrderTotalsViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/OpcOrderTotalsViewComponent.cs) |
| `FlyingShoppingCartViewComponent` | `Themes/Pacific/Views/Shared/_Root.cshtml` only (its generic view is not in the `.csproj`, so it's never deployed) | [Components/FlyingShoppingCartViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/FlyingShoppingCartViewComponent.cs) |
| `OpcFreeShippingBannerViewComponent` | not invoked by any view in this repo | [Components/OpcFreeShippingBannerViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/OpcFreeShippingBannerViewComponent.cs) |
| `CategoryProductsViewComponent` (up to `count`=8 products from the product's first category) | not invoked by any view in this repo | [Components/CategoryProductsViewComponent.cs](../../Plugins/Kivvi.Plugin.Misc.Opc/Components/CategoryProductsViewComponent.cs) |

### Static assets

| File | Purpose |
|---|---|
| `Contents/js/public.opc.js` | Checkout page client logic. Header cart count via `ShoppingCart.setCartQty`, using `shoppingCartSelectors.cartQtySelector` (default `'.header-links .cart-qty'`) |
| `Contents/js/public.buynow.js` | Buy Now button |
| `Contents/js/public.cartqty.js` | Wraps cart qty inputs with − / + steppers, triggers theme `change` handler |
| `Contents/js/public.siteloader.js`, `Contents/css/public.siteloader.css` | Site-wide loading indicator |
| `Contents/css/public.theme-overrides.css` | Fixes for SevenSpikes plugin CSS (vendor files under `Nop.Web/Plugins/` are replaced on upgrade) |
| `Contents/css/styles.css`, `styles.rtl.css` | Checkout styles |
| `Themes/Pacific/Content/css/style.css`, `style.rtl.css`, `js/custom.js` | Pacific-only styles and flying cart JS |

## Data

No tables, no migrations. State is kept in:

- `OpcSettings` (setting table).
- Core customer generic attributes: `NopCustomerDefaults.SelectedPaymentMethodAttribute`,
  `SelectedShippingOptionAttribute`, `CheckoutAttributes`.
- `Customer.BillingAddressId` / `ShippingAddressId`.
- Session keys `OpcDefaults.BillingAddressSessionKey` (`"OpcBillingAddress"`),
  `ShippingAddressSessionKey` (`"OpcShippingAddress"`).

## Settings & permissions

Admin page: `Admin/Opc/Configure`, menu "Opc → Configuration", 5 tabs.

| Tab | Setting | Install default |
|---|---|---|
| General | `EnableOnePageCheckout` | `true` |
| General | `BypassShoppingCartPage` | `true` |
| General | `ShowShoppingCartInCheckout` | `true` |
| General | `ShowDiscountBoxInCheckout` | `true` |
| General | `ShowGiftCardBoxInCheckout` | `true` |
| General | `ShowCheckoutAttributesInCheckout` | `true` |
| General | `ShowOrderReviewDataInCheckout` | `true` |
| General | `ShowEstimateShippingInCheckout` | `true` |
| General | `IsShoppingCartEditable` | `false` |
| General | `EnableBuyNowButton` | `false` |
| Billing address | `PreselectPreviousBillingAddress` | `true` |
| Billing address | `PreselectShipToSameAddress` | `true` |
| Billing address | `DefaultBillingAddressCountryId` | `0` |
| Billing address | `SaveBillingAddressOnChangeFields` | all address fields |
| Shipping address | `PreselectPreviousShippingAddress` | `true` |
| Shipping address | `DefaultShippingAddressCountryId` | `0` |
| Shipping address | `SaveShippingAddressOnChangeFields` | all address fields |
| Shipping method | `UpdateShippingMethodsOnChangeShippingAddressFields` | all address fields |
| Shipping method | `InsideZoneStateProvinceNames` (no admin UI; All settings) | `Dhaka` (`OpcDefaults`) |
| Shipping method | `InsideZoneShippingMethodName` (no admin UI; All settings) | `Inside Dhaka` |
| Shipping method | `OutsideZoneShippingMethodName` (no admin UI; All settings) | `Outside of Dhaka` |
| Payment method | `UpdatePaymentMethodsOnChangeBillingAddressFields` | all address fields |
| Payment method | `UpdatePaymentMethodsOnChangeShippingAddressFields` | all address fields |

"All address fields" = `OpcExtension.GetAddressPropertiesAsync(true)`.

Permission: `ManageKivviOpc` ("Kivvi One Page Checkout. Manage One Page Checkout", category
`Kivvi`), granted to Administrators. Without it the admin menu node is not added.

Core settings the plugin reads or **writes**:

| Setting | Use |
|---|---|
| `OrderSettings.CheckoutDisabled`, `AnonymousCheckoutAllowed` | Checkout entry guards |
| `CustomerSettings.RequireRegistrationForDownloadableProducts` | Forces login |
| `ShippingSettings.FreeShippingOverXEnabled`, `FreeShippingOverXValue`, `FreeShippingOverXIncludingTax` | Free shipping strip / banner |
| `ShoppingCartSettings.MiniShoppingCartEnabled` | Flying cart |
| `CustomerSettings.CountryEnabled` | **Set to `false`** by `OpcPlugin.UpdateAsync` |
| `CatalogSettings.NumberOfProductTags` | **Set to `10`** (`OpcDefaults.PopularProductTagsCount`) by `OpcPlugin.UpdateAsync` |

## Business rules

### Checkout entry
1. With `EnableOnePageCheckout` on, every public `CheckoutController` action except `Completed` redirects to `Opc/Checkout` (`OpcActionFilter`). Area (admin) requests are skipped.
2. `Checkout` redirects to Homepage when `CheckoutDisabled` is on or the cart is empty.
3. `Checkout` redirects to the core `Checkout` route when `EnableOnePageCheckout` is off.
4. A guest gets `Challenge()` (login) when anonymous checkout is off, or when the cart has a downloadable product and `RequireRegistrationForDownloadableProducts` is on.
5. Each `Checkout` load calls `ResetCheckoutDataAsync` (clears shipping option, payment method, reward points, checkout attributes; keeps addresses) and removes discount coupons that no longer validate.

### Cart page
6. `OverrideShoppingCartController.Cart()` redirects to the `Opc` route when `BypassShoppingCartPage` is on.
7. `StartCheckout` parses and validates checkout attributes; on warnings it redisplays the cart. Otherwise a registered customer or an allowed guest goes to `Checkout`; a guest who must register gets `Challenge()`.

### Confirm order (`ConfirmOrder`, JSON)
8. Fails with `Checkout.MinOrderPlacementInterval` when the minimum order interval is not met.
9. When shipping is required and pickup in store is not chosen:
   - `ShipToSameAddress=true` copies the billing address id to the shipping address id.
   - Otherwise the posted `ShippingNewAddress.*` fields and custom attributes are validated and saved as **both** shipping and billing address. No shipping address → `Kivvi.Opc.Shipping.NotSet`.
10. Payment form is validated by the selected payment plugin. No plugin while payment is required → `"Payment method not available"` (not localized).
11. Shipping required with no selected shipping option → `"Shipping method not available"` (not localized).
12. Checkout attributes are re-parsed and cart warnings are added to the error list.
13. Any error returns `{ error: 1, Errors: [...] }`. Success returns `{ success: 1, RedirectUrl }` to `CheckoutCompleted`.
14. Non-redirect payment methods run `PostProcessPaymentAsync` inside `ConfirmOrder`. Redirection methods return a `RedirectUrl` to `PostProcessPaymentAfterRedirect`, because a redirect can't happen from an AJAX response.
15. `PostProcessPaymentAfterRedirect` only processes orders created less than 3 minutes ago with a Redirection-type payment method. Otherwise it goes to Homepage.
16. Exceptions are logged and return `Kivvi.Opc.Common.Error`.

### Buy Now
17. Buy Now renders only when `EnableOnePageCheckout` and `EnableBuyNowButton` are on, **and** the widget plugin `Kivvi.Plugin.Widgets.AdvanceCart` is **not** active.
18. The `Footer` widget (scripts) has the same `AdvanceCart` / `EnableOnePageCheckout` guard.

### Free shipping progress
19. Hidden when free-shipping-over-X is off or ≤ 0, the cart is empty, or the cart needs no shipping.
20. Uses the subtotal after discounts, on the `FreeShippingOverXIncludingTax` basis. Qualified only when the subtotal is **strictly greater than** the threshold, same as core.
21. Hidden when the cart is free-shipping for another reason (customer role, all free-ship items) and the threshold is not reached.
22. Percentage is rounded away from zero and capped at 100. "Shop More" links to Homepage.

### Site loader
23. Runs on every non-`/admin` page through `PageRenderingEvent`, regardless of widget activation.
24. Shows after 250 ms, stays at least 400 ms, auto-hides after 30 s.
25. URLs containing `addproducttocart` (also matches `addproducttocartcheckout`) show a blocking overlay. `opc/confirmorder` keeps the overlay until a response comes back without a redirect URL.
26. When a locale resource is missing (the lookup returns the key), English fallback text is shown.

### Form fix-ups (only for fields the posted form leaves out — `OpcExtension.FormHasField`)
27. `RegisterModel`: when no `ConfirmEmail` is posted, `ConfirmEmail := Email` and its error is cleared. `ConfirmPassword` is mirrored from `Password` when it's absent **or posted empty**. On Voyage the confirm row is hidden (`voyage.storefront.css`), so the password is entered once. A filled-in confirmation that differs is still rejected by core.
28. `CustomerAddressEditModel`: for each of `LastName` (fallback `"."`), `Email` (fallback: account email), `Company`, `City`, `County`, `ZipPostalCode`, `Address2`, `FaxNumber`, the fallback and the error clear apply only when `Address.<Field>` isn't posted. Voyage's address form posts them, so core required-field validation applies.
29. `CustomerInfoModel`: when no `Email` is posted, it is reset to the current account email. Voyage posts `Email`, so customers can change their email (core rules apply).
30. **Checkout address email** (optional on Voyage): the Voyage address partials show an "Email (optional)" input (`Kivvi.Opc.Address.Fields.EmailOptional`, plugin 4.70.1.19) with no required marker and no client required rule (hand-written input, so no `data-val-required`). It is prefilled with the address email or the account email; a `*.invalid` placeholder is shown as empty. An entered email is format-checked by core `AddressValidator` and saved when Confirm re-saves the billing address (Email isn't a save-on-change field). When a checkout address has no email, it gets `OpcExtension.GetCheckoutAddressEmail`, which is the account email or, for a guest, `{phone digits}@local.invalid` (`OpcDefaults.GuestAddressEmailDomain`; customer GUID if there's no phone). A placeholder (any `*.invalid` address) is rebuilt on every save (`OpcExtension.NeedsCheckoutAddressEmail`), because the OPC auto-saves the address on field changes, possibly before the phone is typed. This is applied in `CheckoutAddressEmailModelReceivedConsumer` (bound `CheckoutBillingAddressModel` / `CheckoutShippingAddressModel`, error cleared) and in `OpcController.EnsureAddressEmailAsync` (form-built addresses: `ValidateAddress`, `SaveOrUpdateAddress`, `SaveAddress`, `UpdateSelectedAddressAsync`). **Guests get no order emails**: `.invalid` never delivers.
31. **Voyage checkout hides** "Ship to same address" (always ticked), Company (unless required) and Country (once one is preselected; set "Default billing/shipping address country" in OPC admin).
32. **Default state / province** (`OpcSettings.DefaultStateProvinceId`, admin Billing address tab, listing the states of the default billing country): a new checkout address with no state starts on it, provided the state is in the address's state list (Voyage address partials). Plugin update 4.70.1.18 seeds it with `OpcDefaults.InitialDefaultStateProvinceId` (70, a SuperMart DB id), but only while it's unset and the state exists.
33. **State / province autocomplete** (Voyage): [Themes/Voyage/Content/js/opc.voyage.js](../../Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Content/js/opc.voyage.js) turns `#BillingNewAddress_StateProvinceId` / `#ShippingNewAddress_StateProvinceId` into a Select2 with a search box. It uses the Pacific fuzzy matcher (exact > prefix > word prefix > substring > letters in order > Levenshtein ≤1 for terms up to 4 chars, ≤2 for longer), with the best match first. It re-attaches after every ajax call and fires no `change` on attach. It's styled in `opc.voyage.css`.
34. **Shipping zone preselect** (plugin 4.70.1.21): when the address being shipped to has a state in `InsideZoneStateProvinceNames` (comma-separated, matched case-insensitively by name or abbreviation), the shipping method named `InsideZoneShippingMethodName` is selected. Any other state selects `OutsideZoneShippingMethodName`. The rule is applied in `OpcModelFactory.ApplyShippingZoneRuleAsync`, which every shipping-method load goes through: the initial `Checkout` render, `LoadShippingMethod`, `LoadShippingMethodByAddress` and `LoadShippingMethodByStateProvince`. It overrides core's "last saved option" selection, and the result is saved as `SelectedShippingOptionAttribute`, so totals use it. The customer can still pick the other method by hand, until the next reload. The rule is skipped when the state is unknown, `InsideZoneStateProvinceNames` is empty, or the zone's method isn't offered. The names must match the live shipping method names exactly (trimmed, any case).
    - **Initial render:** methods are quoted after ship-to-same has been applied. When no address is saved yet (a new form), they are quoted for a state-only address: the form's state, otherwise `DefaultStateProvinceId`. Before this, a guest saw "Shipping options could not be loaded" until the address was saved.
    - **State dropdown change:** `public.opc.js` calls `opc/loadshippingmethodbystateprovince` right away (`ShippingMethod.loadShippingMethodByStateProvinceUrl`, set in the Voyage `Checkout.cshtml`), then reloads the order total. It handles `#BillingNewAddress_StateProvinceId` when ship-to-same is ticked, and `#ShippingNewAddress_StateProvinceId` otherwise; it does nothing with pickup in store. This is needed because a half-filled form fails the auto-save, so the address-based reload never reaches the server.
    - The settings are seeded on plugin update only while they don't exist, so they appear under All settings. An admin value is kept, an empty one included, and an empty value switches the rule off.

### Catalog
30. `KivviProductModelFactory` fills product tags for a grouped product's associated products. The core factory skips them.

## Edge cases & known limits

- **Pacific theme overrides are inactive on this store.** Only `Voyage` and `DefaultClean` exist under [src/Presentation/Nop.Web/Themes/](../../Presentation/Nop.Web/Themes/). Everything under `Themes/Pacific/` is never resolved: no flying cart, no Pacific layouts. Voyage uses the plugin's `Themes/Voyage/` views (see above).
- **The Voyage flyout is a vendor copy.** Re-diff it on every Voyage upgrade.
- **`Themes/Pacific/Views/_ViewImports.cshtml` still has `@addTagHelper *, Kivvi.Plugin.Misc.Actions`.** That assembly isn't in this repo; the line was removed from the generic `Views/_ViewImports.cshtml` only.
- **Orphan components:** `OpcFreeShippingBannerViewComponent` and `CategoryProductsViewComponent` are not invoked anywhere in this repo. They were called from Kivvi theme views that weren't brought over.
- **Widget zones need activation.** Buy Now buttons and the `Footer` scripts (`public.buynow.js`, `public.cartqty.js`) render only when the plugin is in `WidgetSettings.ActiveWidgetSystemNames`. The source comment says it isn't, on the original store.
- **`UpdateAsync` changes core settings.** Plugin update turns off `CustomerSettings.CountryEnabled` and forces `NumberOfProductTags = 10`, store-wide.
- **Locale resources** (`PluginResouces()`) are added only in `UpdateAsync`, not in `InstallAsync`. A fresh install shows resource keys until the plugin is updated. Many keys (Login, Register, Account, Search) belong to Kivvi theme views that don't exist here. The free-shipping banner text is hard-coded to "Bangladesh".
- **SEO language prefix** binds to the first language only. Other languages don't match the OPC routes.
- **"Payment method not available" / "Shipping method not available"** are hard-coded English.
- **`ConfirmOrder` with a new shipping address** also overwrites the billing address with the shipping fields (rule 9).
- **Naming:** the plugin is `Kivvi.*`, not `SuperMart.Plugin.*`. `obj/` and `FLYING_CART_*.md` still use the old `NopStation.Plugin.Misc.Opc` name.

## Related

- Overrides core: `Nop.Web.Controllers.CheckoutController` (via filter), `ShoppingCartController.Cart` / `StartCheckout`, `ProductModelFactory`.
- Pacific flying cart notes: [FLYING_CART_DOCUMENTATION.md](../../Plugins/Kivvi.Plugin.Misc.Opc/FLYING_CART_DOCUMENTATION.md).
