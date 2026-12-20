# Feature: Overview and Specifications under the SKU on the product page

> **Status:** Approved (2026-12-20, collapsible layout)
> **Owner plugin:** `SuperMart.Plugin.Misc.VendorFixes` (existing)
> **Created:** 2026-12-20
> **Last Updated:** 2026-12-20

## Overview

On the product page (Voyage theme), Overview (full description) and Specifications sit in a tab box
below the product picture. They move into the right-hand column, directly under the SKU and above
the quantity / Add to cart row. Reviews and Contact Us stay in the tab box.

## Current Behaviour

- The tab box is rendered by `SevenSpikes.Nop.Plugins.NopQuickTabs` in the widget zone
  `seven_spikes_product_tabs`, after `.product-essential`.
- The SKU is rendered by the core partial `_SKU_Man_GTIN_Ven`, which receives the full
  `ProductDetailsModel`, including `FullDescription` and `ProductSpecificationModel`.
- No widget zone exists between the SKU and the Add to cart row.
- The theme's `extended-gallery` layout setting also moves the tabs to the right column, but it puts
  them below the share buttons and changes the picture gallery, so it does not meet the request.

## Public Interface

- Two collapsible sections under the SKU: **Overview** (open on load) and **Specifications**
  (closed on load). Each opens and closes independently.
- Built with native `<details>` / `<summary>`: no script, keyboard accessible.
- The Overview and Specifications tabs no longer appear in the tab box. Reviews becomes its first tab.
- On mobile the sections keep the same position: after the SKU, before Add to cart.

## Business Rules

1. Sections render only on the product details page of a simple product. Quick View and the variants
   of a grouped product use the same partial and stay unchanged.
2. Overview is omitted when `FullDescription` is empty. Specifications is omitted when there are no
   specification attributes.
3. The specification table reuses the existing `_ProductSpecifications` partial.
4. The content is rendered by the server, so it does not jump after page load.

## Edge Cases

| Scenario | Expected behaviour |
|---|---|
| No description and no specifications | Nothing is added under the SKU |
| SKU hidden or empty | Sections still render in the same position |
| Long description | Pushes Add to cart down while open; the customer can collapse it |
| Grouped product | Unchanged, the existing accordion stays |
| Description also rendered in `.product-collateral` once its tab is off | Hidden on this page with CSS, so content is never shown twice |

## Settings

No new settings. Two existing Nop Quick Tabs settings must be switched off in admin, on each
environment, when this is deployed:

| Setting | New value |
|---|---|
| `EnableProductFullDescriptionTab` | false |
| `EnableProductSpecificationsTab` | false |

These also remove the two tabs from grouped products, which would then need their description
shown elsewhere. Check whether the store has any grouped products before switching them off.

## Permissions

None.

## Localization Keys

- `Plugins.Misc.VendorFixes.ProductDetails.Overview` = "Overview"
- `Plugins.Misc.VendorFixes.ProductDetails.Specifications` = "Specifications"

## Migrations

None. The plugin version is raised so `UpdateAsync` adds the two resources.

## Extension Seam

- [x] View override via `ViewLocationExpander`: `_SKU_Man_GTIN_Ven`
- [x] Event consumer: `PageRenderingEvent` (existing), adds the stylesheet

## Planned Files (`src/Plugins/SuperMart.Plugin.Misc.VendorFixes/`)

- `Views/Product/_SKU_Man_GTIN_Ven.cshtml`: renders core's partial, then the two sections
- `Views/_ViewImports.cshtml`
- `Infrastructure/ViewLocationExpander.cs` and `Infrastructure/NopStartup.cs`
- `Content/Styles/product-details-under-sku.css`
- `VendorFixesDefaults.cs`, `VendorFixesPageRenderingConsumer.cs`, `VendorFixesPlugin.cs`
  (resources), `plugin.json`, `.csproj` (version, copy views)
- Docs: feature 04, the plugin `AGENTS.md`, the Features table in the root `AGENTS.md`

## Decisions

1. Collapsible sections: Overview open, Specifications closed.
2. Reviews and Contact Us stay in the box below.

## Acceptance Criteria

- [ ] Overview and Specifications appear under the SKU and above Add to cart, on desktop and mobile
- [ ] Neither appears a second time anywhere on the page
- [ ] Reviews and Contact Us tabs still load and submit
- [ ] The "Be the first to review" link still opens Reviews
- [ ] Add to cart still works with the sections open and closed
- [ ] Quick View and grouped product variants are unchanged
- [ ] Empty sections are not shown
- [ ] All text is localized
- [ ] No `SevenSpikes.*`, core or theme files modified
- [ ] Solution builds without new warnings
