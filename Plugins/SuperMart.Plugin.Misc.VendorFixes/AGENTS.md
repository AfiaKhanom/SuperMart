# SuperMart.Plugin.Misc.VendorFixes

Home for non-invasive workarounds for bugs in vendor (SevenSpikes / Nop-Templates) plugins, which
must never be edited in place. Each fix is scoped to the vendor page it repairs and documented
below. When a vendor release ships its own fix, remove ours.

## Structure

| File | Purpose |
|---|---|
| `VendorFixesPlugin.cs` | `BasePlugin`, `IMiscPlugin`. Adds and removes the locale resources |
| `VendorFixesDefaults.cs` | System name, target route values, script paths |
| `Infrastructure/VendorFixesPageRenderingConsumer.cs` | `IConsumer<PageRenderingEvent>`. Appends each fix script on its target route only |
| `Content/Scripts/spc-category-groups-fix.js` | SPC category list save fix |
| `Content/Styles/product-details-hide-attribute-title.css` | Hides attribute titles on product details page |
| `Infrastructure/NopStartup.cs`, `Infrastructure/ViewLocationExpander.cs` | Serve the plugin's SKU partial in place of core's |
| `Views/Product/_SKU_Man_GTIN_Ven.cshtml` | Core's SKU partial plus Overview and Specifications |
| `Content/Styles/product-details-under-sku.css` | Styles those sections and hides the duplicates below the product |

No entities, migrations, settings or permissions (nop auto-registers `IConsumer<T>`). Locale
resources use the prefix `Plugins.Misc.VendorFixes`; raise the plugin version when adding one.

**Why not a widget zone:** an `IWidgetPlugin` renders only when its system name is in
`WidgetSettings.ActiveWidgetSystemNames`, which installing the plugin does not do. The first
version used `admin_header_after` and rendered nothing. `PageRenderingEvent` is published by
`_AdminLayout` on every admin page regardless of widget settings.

## Fixes

### SPC category list save (feature 02)

- **Vendor:** `SevenSpikes.Nop.Plugins.SmartProductCollections`, script
  `Areas/Admin/Content/Scripts/SmartProductCollectionsCategoriesAdmin.min.js`
- **Pages:** `/Admin/CategoriesProductCollectionsAdmin/Settings` (category list + Tab Builder) and
  `/Admin/CustomProductCollectionsAdmin/UpdateProductsGroup/{id}` (Tab Builder only; reloads the
  page after a tab is created)
- **Mechanism:** `$.ajaxPrefilter` rewrites `categoryGroupIds` on the vendor's
  `SaveCategoryGroupIdsSetting` POST, and form `submit` fixes the hidden `#CategoryGroupIds` field
- **Tab Builder:** when an Add New click produces no vendor `CreateGroupItem` (handlers lost under
  Kendo 2024), the script POSTs it itself and reloads the tabs via the chip's pencil. A prefilter
  fills a 0 `groupId` / `categoryId`. Chip ids are copied onto `span.sortable` for the vendor handlers
- Spec: [spc-category-groups-save-fix-spec.md](../../contexts/specs/spc-category-groups-save-fix-spec.md)
- Feature: [feature-02-spc-category-groups-save-fix.md](../../contexts/features/feature-02-spc-category-groups-save-fix.md)

### Hide product attribute titles (storefront tweak)

- **Page:** public `Product/ProductDetails` (no area)
- **Markup:** core `Views/Product/_ProductAttributes.cshtml`, `<dt id="product_attribute_label_{id}">`
  (holds `label.text-prompt`, required `*`, attribute description)
- **Mechanism:** `AppendCssFileParts` adds `Content/Styles/product-details-hide-attribute-title.css`,
  which sets the `dt` to `display: none`. Quick View / Ajax Cart popups are not affected
- Not a vendor bug: cosmetic request. Remove the CSS file and consumer branch to revert

### Overview and Specifications under the SKU (feature 04)

- **Page:** public `Product/ProductDetails`, simple products only
- **Mechanism:** view override of `_SKU_Man_GTIN_Ven`
- **Needs:** the description and specifications tabs switched off in the Nop Quick Tabs settings
- Feature: [feature-04-product-details-under-sku.md](../../contexts/features/feature-04-product-details-under-sku.md)

## Adding a fix

1. Add the route constants and script path to `VendorFixesDefaults`.
2. Add a route check and `AppendScriptParts` call in `VendorFixesPageRenderingConsumer`.
3. Document it here and in `src/contexts/features/`.

## Build note

While Nop.Web runs, the core DLLs and this plugin's DLL are locked. Stop the app, then build this
project alone with `dotnet build <csproj> -p:BuildProjectReferences=false`.
