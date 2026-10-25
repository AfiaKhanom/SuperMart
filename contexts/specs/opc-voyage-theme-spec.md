# Feature: One Page Checkout — Voyage theme support

> **Status:** Approved (2026-10-20)
> **Owner plugin:** `Kivvi.Plugin.Misc.Opc`
> **Created:** 2026-10-20
> **Last Updated:** 2026-10-20

## Overview

SuperMart runs the Voyage theme (Nop-Templates / SevenSpikes). The Opc plugin was built for
Pacific: every theme-specific view lives under `Themes/Pacific/` and never resolves on Voyage, and
several plugin-wide pieces assume Pacific markup. Some of them break Voyage today (the header
mini-cart). This feature makes the OPC checkout and its storefront touchpoints look and behave
natively on Voyage, without editing Voyage files, and keeps the generic views as a fallback for any
other theme.

Base behaviour: [feature-01-one-page-checkout.md](../features/feature-01-one-page-checkout.md).

## Current problems (verified in source)

| # | Problem | Cause |
|---|---|---|
| P1 | Voyage header mini-cart broken on every page: no `#topcartlink` cart link, no Voyage remove buttons, no `data-flyoutCartUrl` | Plugin's generic [Views/Shared/Components/FlyoutShoppingCart/Default.cshtml](../../Plugins/Kivvi.Plugin.Misc.Opc/Views/Shared/Components/FlyoutShoppingCart/Default.cshtml) wins over `Themes/Voyage/Views/Shared/Components/FlyoutShoppingCart/Default.cshtml` (plugin `Views/Shared` is searched before core theme locations) |
| P2 | Checkout page uses generic plugin markup and `Contents/css/styles.css`; doesn't match Voyage | No `Themes/Voyage/` views in plugin |
| P3 | Header cart count isn't updated after OPC cart edits | `public.opc.js` writes to `.header-links .cart-qty` (Pacific); Voyage count sits in `#flyout-cart .cart-qty` and `.responsive-nav-wrapper .cart-button .cart-qty` |
| P4 | Voyage Register: what the customer types in Confirm email / Confirm password is overwritten, so a mismatch is never caught | `RegisterModelReceivedConsumer` always mirrors `Email`→`ConfirmEmail`, `Password`→`ConfirmPassword` |
| P5 | Voyage My account → Info: an email change is silently dropped | `CustomerInfoModelReceivedConsumer` always resets `Email` |
| P6 | Voyage address form: required Last name / Email / City / Zip / Company errors are cleared, so incomplete addresses save | `CustomerAddressModelReceivedConsumer` always clears those `ModelState` errors |

## Entities

None. No schema change, no migration.

## Admin Interface

No change. Existing `Admin/Opc/Configure` settings keep their meaning.

## Public Interface

### View overrides (new, plugin-hosted, Voyage only)

All new views go under `src/Plugins/Kivvi.Plugin.Misc.Opc/Themes/Voyage/Views/`. They resolve only
when the store theme is `Voyage` (existing `ViewLocationExpander` order: plugin
`Themes/{theme}` → plugin `Views` → core/theme).

| View | Purpose |
|---|---|
| `Opc/Checkout.cshtml` | Voyage layout of the one-page checkout: left column = steps (billing, free-shipping progress, shipping address, shipping method, payment method, estimate shipping); right column = order summary (cart items, discount, gift card, checkout attributes, totals, confirm button). Uses Voyage classes (`page checkout-page`, `page-title`, `order-summary-content`, `cart`, `button-1`). Same element ids and JS `init` calls as the generic view so `public.opc.js` works unchanged. |
| `Opc/OpcShoppingCart.cshtml` | Order summary block in Voyage markup |
| `Opc/ShoppingCartItems.cshtml` | Cart table in Voyage `table.cart` markup; editable qty/remove when `IsShoppingCartEditable` |
| `Shared/Components/OpcOrderTotals/Default.cshtml` | Totals in Voyage `.cart-footer .totals` markup |
| `Shared/Components/FlyoutShoppingCart/Default.cshtml` | Copy of Voyage's flyout markup; the only change is that the Checkout button goes straight to the `Opc` route when `EnableOnePageCheckout` is on (saves the redirect hop through `OpcActionFilter`) |
| `Shared/Components/ProductBoxBuyNow/Default.cshtml` | Buy Now button styled as a Voyage product-box button |
| `Shared/Components/ProductDetailsBuyNow/Default.cshtml` | Buy Now button styled next to Voyage's Add to cart |

Views not listed (address forms, shipping/payment method lists, pickup points, discount/gift card
boxes, confirm order) keep using the generic `Views/Opc/*`. Their look is adjusted with CSS only.

### Static assets (new)

| File | Purpose |
|---|---|
| `Themes/Voyage/Content/css/opc.voyage.css` | Voyage-specific checkout styling, loaded by the Voyage `Checkout.cshtml` **instead of** `Contents/css/styles.css` |
| `Themes/Voyage/Content/css/opc.voyage.rtl.css` | RTL counterpart, loaded when the working language is RTL |

Both are copied to output via the plugin `.csproj` (same pattern as existing `Contents/**`).

### Removed

| File | Reason |
|---|---|
| `Views/Shared/Components/FlyoutShoppingCart/Default.cshtml` (generic) | Fixes P1. Each theme then uses its own flyout (Voyage via the plugin override above; DefaultClean via core). Pacific keeps its own plugin override. |

### Changed

| File | Change |
|---|---|
| `Contents/js/public.opc.js` | `ShoppingCart` reads the cart-count selector from `shoppingCartSelectors.cartQtySelector`, falling back to `'.header-links .cart-qty'` when it isn't set. Voyage `Checkout.cshtml` passes `'.cart-qty'`. Fixes P3. |
| `Services/RegisterModelReceivedConsumer.cs` | See rule 6. Fixes P4. |
| `Services/CustomerInfoModelReceivedConsumer.cs` | See rule 7. Fixes P5. |
| `Services/CustomerAddressModelReceivedConsumer.cs` | See rule 8. Fixes P6. |

## Business Rules

1. With the store theme `Voyage`, `order/checkout` renders `Themes/Voyage/Views/Opc/Checkout.cshtml`. With any other theme, rendering is unchanged (Pacific → Pacific views; others → generic views).
2. The Voyage checkout loads `opc.voyage.css` (or `.rtl.css`) plus the Select2 assets the generic view already loads. It does **not** load `Contents/css/styles.css`.
3. Every element id, form id and JS `init` call in the Voyage checkout matches the generic `Views/Opc/Checkout.cshtml` (`#opc`, `#checkout-billing-load`, `#opc-billing-form`, `#checkout-shipping-load`, `#opc-shipping-form`, `#checkout-shipping-method-load`, `#checkout-payment-method-load`, `#shopping-cart-items`, `#order-total-custom`, `#error-message-list`, `#confirm-order-button`, `#free-shipping-progress`). Server endpoints are unchanged.
4. The Voyage header mini-cart renders Voyage's markup on every page. Its Checkout button links to `Url.RouteUrl("Opc")` when `OpcSettings.EnableOnePageCheckout` is true, otherwise keeps Voyage's original target (`LoginCheckoutAsGuest` for allowed guests, else `Checkout`).
5. After an OPC cart update or delete, every element matching the configured cart-count selector shows the new count, and `#flyout-cart` is replaced with the freshly rendered theme flyout (`GetFlyOutCart`, unchanged).
6. **Register:** `ConfirmEmail` is set from `Email` and its error cleared **only when** the posted form has no `ConfirmEmail` key. The same applies to `ConfirmPassword` / `Password`.
7. **Customer info:** `Email` is reset to the current account email and its error cleared **only when** the posted form has no `Email` key. On Voyage (which posts `Email`), core behaviour applies: the customer can change their email, subject to core validation.
8. **Account address:** each fallback (`LastName` → `"."`, `Email` → account email) and each error clear (`LastName`, `Email`, `Company`, `City`, `County`, `ZipPostalCode`, `Address2`, `FaxNumber`) applies **only when** the posted form has no `Address.<Field>` key.
9. "Has key" in rules 6–8 means `HttpContext.Request.HasFormContentType && Request.Form.ContainsKey(key)`, read through `IHttpContextAccessor`. Without a form request, consumers behave as "key absent", i.e. as today.
10. Buy Now on Voyage renders only under the existing conditions (plugin active as widget, `EnableOnePageCheckout`, `EnableBuyNowButton`, `Kivvi.Plugin.Widgets.AdvanceCart` not active). This feature doesn't activate the widget or change settings.
11. No new user-visible strings are hard-coded. Voyage views reuse existing resources (`Checkout`, `Checkout.ConfirmButton`, `ShoppingCart.*`, `Kivvi.Opc.*`, `SevenSpikes.Themes.Voyage.HeaderShoppingCartText`). If a new key is needed, it goes into `OpcPlugin.PluginResouces()` and `plugin.json` `Version` is bumped (4.70.1.16 → 4.70.1.17).

## Edge Cases

| Scenario | Expected behaviour |
|---|---|
| Store theme switched to DefaultClean | Generic OPC views; core flyout (generic override removed); cart count via default selector |
| Store theme switched to Pacific | Unchanged Pacific behaviour (Pacific folder untouched) |
| Voyage upgraded by vendor | Plugin's Voyage flyout copy may drift from the new vendor markup. Re-diff `Themes/Voyage/Views/Shared/Components/FlyoutShoppingCart/Default.cshtml` against the vendor file on every Voyage upgrade (listed in feature doc) |
| `voyage.js` binds mini-cart handlers directly (not delegated) | After `GetFlyOutCart` replaces `#flyout-cart`, hover/remove handlers may be lost. Verify during implementation; if lost, re-trigger Voyage's init or update only inner content. Called out in acceptance |
| Stale deployed copy of the removed generic flyout under `src/Presentation/Nop.Web/Plugins/Kivvi.Plugin.Misc.Opc/` | Build doesn't delete output files. The deployed copy must be removed too, or P1 persists |
| Simplified (Kivvi-style) register form posted on a future theme | Rules 6–8 still mirror/clear, because the keys are absent |
| Crafted POST on Voyage Info with a different `Email` | Treated as a normal email change (core rules: uniqueness, re-validation if enabled). This is the intended behaviour change from P5 |
| Cart empties on checkout | Existing `#opc` → empty-cart message; header count set to 0 via selector |
| Mobile / responsive | Voyage checkout is single column on mobile and two columns from Voyage's desktop stylesheet up; uses the same breakpoints as Voyage's `mobile.css` / `768.css` / `1260.css` |

## Settings

None added or changed.

## Permissions

None added or changed.

## Localization Keys

None expected (rule 11).

## Migrations

None.

## Dependencies

- Core services: `IHttpContextAccessor` (consumers), existing `OpcController` endpoints.
- Other plugins: none referenced. Voyage markup/classes used as CSS/HTML contract only. No `ProjectReference` to `SevenSpikes.*`.
- NuGet: none.

## Extension Seam

- [x] View override via `ViewLocationExpander`: `Themes/Voyage/Views/...` (table above)
- [x] Event consumer: existing `ModelReceivedEvent<BaseNopModel>` consumers, narrowed
- [x] Widget zone: existing `ProductBoxAddinfoAfter`, `ProductDetailsAddInfo` (new Voyage view only)
- [ ] DI override: none new
- [x] No Voyage, SevenSpikes, core or Pacific files modified

## Implementation notes (2026-10-20)

Differences from the approved text, found during implementation:

| Item | What happened | Why |
|---|---|---|
| P1 | The generic flyout view was removed as planned, but it was **never deployed**: it had no `.csproj` copy entry and views aren't compiled into the dll. The live header mini-cart was already Voyage's. | P1 was a source-level defect only |
| `Shared/Components/OpcOrderTotals/Default.cshtml` (Voyage) | **Not added** | The generic totals view already renders the core `total-info` / `table.cart-total` markup that Voyage styles; a copy would be identical |
| `Shared/Components/OpcFooter/Default.cshtml` (Voyage) | **Added** | The generic footer loads `Contents/css/styles.css` site-wide (would restyle Voyage) and `public.cartqty.js` (would double Voyage's own cart qty steppers). The Voyage version loads `opc.voyage.css` (which also holds the Buy Now styles) and `public.buynow.js` only |
| `Views/_ViewImports.cshtml` (generic) | Removed `@addTagHelper *, Kivvi.Plugin.Misc.Actions` | That assembly isn't in the repo; the Voyage checkout renders generic partials that inherit this file. Pacific's `_ViewImports` keeps the line (Pacific untouched) |
| Voyage `OpcShoppingCart` | Includes the discount box (`#discount-box`) | The generic view had no discount box container, so `ShowDiscountBoxInCheckout` had no effect outside Pacific |
| Voyage `Checkout` | Re-applies `li.selected` on `.method-list` after ajax reloads | `voyage.js` marks the selected method only once, on page load |
| Voyage `Checkout` | Renders totals without the cart block when `ShowShoppingCartInCheckout` is off | The generic view passes a null `ShoppingCartModel` in that case |
| `.csproj` | `Themes\Voyage\**` copied to output (`Always`) | New files aren't deployed otherwise |

Verified locally (2026-10-20, plugin installed into the local DB for the test): checkout renders the Voyage layout with `opc.voyage.css` and without `Contents/css/styles.css`; the OPC ajax endpoints (`getshoppingcartitems`, `getflyoutcart`, `getordertotals`) return Voyage markup; header mini-cart is Voyage's; register with a mismatched confirm password is rejected; the address form shows the required Last name / Email / City / Zip / Phone errors; a customer-info email change saves; no errors in the app log; `public.opc.js` passes `node --check`. **Not verified:** browser-side flows (address/shipping/payment switching, qty edit, confirm order), RTL, the DefaultClean fallback, Buy Now (Footer widget not active on this store), and the mini-cart Checkout link (hidden for guests because anonymous checkout is off).

## Acceptance Criteria

- [ ] On Voyage, every public page's header mini-cart shows Voyage's cart link, item count and dropdown with remove buttons (P1 fixed)
- [ ] On Voyage, mini-cart Checkout goes directly to `/order/checkout` when OPC is enabled
- [ ] On Voyage, `/order/checkout` renders the Voyage layout, loads `opc.voyage.css`, and doesn't load `Contents/css/styles.css`
- [ ] Billing/shipping address select, add and edit, shipping method, pickup in store, payment method + info, discount, gift card, checkout attributes, qty edit/remove and confirm order all work on Voyage end to end, with the same JSON endpoints as before
- [ ] Changing a cart qty on the Voyage checkout updates the header count (desktop and mobile) and the mini-cart dropdown, and the dropdown still opens and removes items afterwards
- [ ] Voyage checkout renders correctly at mobile, tablet (768) and desktop (1260) widths, and in an RTL language
- [ ] Voyage Register: mismatched Confirm email or Confirm password shows the core validation error
- [ ] Voyage Info: changing the email saves the new email (core rules apply)
- [ ] Voyage address add/edit: leaving a required City/Zip/Last name/Email empty shows the validation error and doesn't save
- [ ] Buy Now, with the widget active and `EnableBuyNowButton` on, appears on Voyage product boxes and product details in Voyage button style, and goes to checkout
- [ ] Switching the theme to DefaultClean: checkout uses generic views, header mini-cart is core's, nothing throws
- [ ] Generic flyout override removed from plugin source **and** from the deployed `Nop.Web/Plugins/Kivvi.Plugin.Misc.Opc/` copy
- [ ] All text localized, no hard-coded strings
- [ ] No core, Voyage, SevenSpikes or Pacific files modified
- [ ] Solution builds without new warnings
- [ ] [feature-01-one-page-checkout.md](../features/feature-01-one-page-checkout.md) updated (Voyage views, consumer rules, Voyage upgrade re-diff note); known-limits entries for P1/P4–P6 removed
