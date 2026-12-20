# Feature 04: Overview and Specifications under the SKU

> Spec: [product-details-under-sku-spec.md](../specs/product-details-under-sku-spec.md)
> Plugin: `SuperMart.Plugin.Misc.VendorFixes` 4.70.2.0

## What it is

On the product page of a simple product, the full description (**Overview**, open) and the
specification attributes (**Specifications**, closed) show as collapsible sections under the SKU,
above Add to cart. Reviews and Contact Us stay in the Nop Quick Tabs box below. A section with no
content is left out.

## How it works

- `ViewLocationExpander` serves the plugin's `_SKU_Man_GTIN_Ven.cshtml`. It renders core's partial,
  then the sections.
- The partial is shared with Quick View and grouped product variants. The sections render only when
  the route is `Product/ProductDetails` and the route's product id is the model's id.
- `product-details-under-sku.css` styles the sections and hides the copies that the theme prints in
  `.product-collateral` once the two quick tabs are off.

## Required admin settings (each environment)

In the Nop Quick Tabs settings, switch off the product full description tab and the product
specifications tab (`tabsettings.enableproductfulldescriptiontab`,
`tabsettings.enableproductspecificationstab`). Until then the content shows both under the SKU and
in the tabs. While those tabs are on, Nop Quick Tabs also prints CSS that hides
`.full-description` and `.product-specs-box` outside its tabs; our stylesheet overrides it.

Switching them off also affects grouped products. The local store had none on 2026-12-20.

## To revert

Switch the two tabs back on and remove the view, the expander registration and the stylesheet.
