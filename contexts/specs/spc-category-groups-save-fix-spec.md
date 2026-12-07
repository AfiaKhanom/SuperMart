# Feature: Smart Product Collections — Category list save fix

> **Status:** Approved (2026-11-22, host: new plugin)
> **Owner plugin:** `SuperMart.Plugin.Misc.VendorFixes` (new) — see Open Question 1
> **Created:** 2026-11-22
> **Last Updated:** 2026-11-22

## Overview

On the admin page **Nop-Templates → Smart Product Collections → Category Product Collections**
(`/Admin/CategoriesProductCollectionsAdmin/Settings`), only one category ever survives a save.
The cause is a bug in the vendor script
`SevenSpikes.Nop.Plugins.SmartProductCollections/Areas/Admin/Content/Scripts/SmartProductCollectionsCategoriesAdmin.min.js`.
Vendor code must not be edited, so a SuperMart plugin injects a corrective script on that page only.

## Root Cause

The vendor serializer builds the `CategoryGroupIds` setting (format
`categoryId:productGroupId,categoryId:productGroupId,...`) and POSTs it to
`CategoriesProductCollectionsAdmin/SaveCategoryGroupIdsSetting` after every add, remove and reorder:

```js
$(".categories-sortable-list span.sortable span[data-categoryid]").each(function () {
    e += categoryId + ":" + groupId;
    a.next("span.sortable span[data-categoryid]").length > 0 && (e += ",");
});
```

1. **Server-rendered items are skipped.** `CategorySettings.cshtml` puts `data-categoryid` on the
   `span.sortable` itself, but the selector expects it on a *child* span (which is how items added
   via autocomplete are built). After a page reload, existing categories are left out of every
   save, so adding a new category overwrites them.
2. **The comma separator is never written.** `a.next(...)` checks the inner span's next sibling,
   which is always the edit-button span, so it never matches.

Evidence: the current DB value of `smartproductcollectionscategorysettings.categorygroupids`
(store 0) is `54:752:851:9`, which is `54:7` + `52:8` + `51:9` without commas.

## Addendum 2026-11-22 — Tab Builder "Add New" tab

Reported after the list fix shipped: with one tab present, clicking the **Add New** tab in the Tab
Builder does nothing. Browser trace: no `CreateGroupItem` request is sent; `#Id` is absent and the
active chip carries the correct ids. The vendor binds that click directly on
`#add-new-item-from-tabstrip-button`, a Kendo TabStrip item (Kendo 2024.1.130); the handler never
runs. The first tab only worked through `.add-new-group-item-button`, which is visible only while
there are zero tabs.

Fix (same script):

1. A capture-phase click listener on `#add-new-item-from-tabstrip-button` and
   `.add-new-group-item-button`. If no `CreateGroupItem` request was sent in the same tick and
   none is pending, the script POSTs `CreateGroupItem` itself (`groupId`, `categoryId` from the
   active chip, plus the anti-forgery token), then reloads the Tab Builder by triggering the active
   chip's pencil, so the server renders the new tab. No double tabs if a vendor handler works.
   (The first attempt forwarded the click to the hidden button. It failed because that vendor
   handler is lost too: the vendor binds all tab handlers after TabStrip init.)
   Root cause confirmed by browser trace: Kendo 2024 rebuilds the tab `<li>` elements and drops
   `id="add-new-item-from-tabstrip-button"`, so the vendor's id-bound handler never attaches. The
   click lands on `span.k-link` inside an id-less `li`. The Add New tab is therefore detected as
   the `#tabstrip` tab whose `aria-controls` panel has `.add-new-item-tabstrip-content`, or else
   the last tab (the vendor always inserts new tabs before it).
   Follow-up: the vendor handler can also send `CreateGroupItem` successfully and then crash while
   inserting the tab client-side (`tabStrip.insertBefore` under Kendo 2024). The tab is created in
   the DB but not shown, and the "no tabs" box and button get hidden. So after **any** successful
   `CreateGroupItem` (response contains `group-item-id`), the script reloads the Tab Builder via
   the active chip's pencil, deferred until the vendor's own done handler has run.
2. Chips added in the current session get their ids copied onto `span.sortable` before a pencil
   or Add New click, so the vendor handlers that read them from there work.
3. A `$.ajaxPrefilter` on `CreateGroupItem` fills a missing `groupId` / `categoryId` from the
   active chip (child-span markup of chips added in the current session).

## Addendum 2026-11-22 — Custom Product Collections Tab Builder

The same Tab Builder (`_ProductGroupItems.cshtml` + `SmartProductCollectionsAdmin.min.js`) is used
on `/Admin/CustomProductCollectionsAdmin/UpdateProductsGroup/{id}`, with the same failure. Example:
group 22 got item 8 in the DB, but the page showed only the "Add New" tab.

- The script is also appended on route Area `Admin`, controller `CustomProductCollectionsAdmin`,
  action `UpdateProductsGroup`.
- The category-list fix runs only when `.category-autocomplete-wrapper` exists. The Tab Builder fix
  runs on both pages.
- On this page `groupId` comes from the hidden `#Id` (same precedence as the vendor) and
  `categoryId` is 0.
- There is no chip to reload through, so after a successful `CreateGroupItem` the page is
  reloaded. Unsaved edits in the top form (title, widget zone, ...) are lost; tabs are saved by
  AJAX individually.

## Entities

None. No schema change.

## Admin Interface

No new screens. Behaviour change on the existing vendor page only:

- Each `SaveCategoryGroupIdsSetting` AJAX request sends the full, correctly separated list of
  every category chip shown, in display order.
- The hidden `#CategoryGroupIds` field holds the same corrected value, so the **Save** button
  posts it too.

## Public Interface

None. The storefront widget reads the setting unchanged.

## Business Rules

1. The value is built from `.categories-sortable-list > span.sortable` in DOM (display) order.
2. For each chip, `categoryId` and `productGroupId` are read from the chip itself or, failing
   that, from its first child carrying `data-categoryid`. Both markup shapes are supported.
3. Entries with `categoryId <= 0` are dropped. Entries with `productGroupId <= 0` are also
   dropped: a group is still being created, and the vendor resends once creation completes.
4. Entries are joined as `c:g` with `,`, with no trailing comma.
5. Correction happens in a `jQuery.ajaxPrefilter` that rewrites only the `categoryGroupIds`
   parameter of requests whose URL equals the wrapper's `data-savecategorygroupidssettingurl`.
   The anti-forgery token, `storeId` and every other request are left untouched.
6. On `submit` of the page form, `#CategoryGroupIds` is recomputed before posting.
7. The script is emitted only when the route is Area `Admin`, controller
   `CategoriesProductCollectionsAdmin`, action `Settings`. Every other admin page gets nothing.
8. If the vendor markup is absent (`.category-autocomplete-wrapper` missing), the script does
   nothing.

## Edge Cases

| Scenario | Expected behaviour |
|---|---|
| Multi-store, store scope selected | `storeId` is still sent by vendor code; only the list is fixed |
| Vendor plugin upgraded with its own fix | Prefilter produces the same value; harmless. Remove the fix afterwards |
| `CreateProductsGroup` fails | Chip is shown but not saved (rule 3); it disappears on reload |
| Existing corrupt value `54:752:851:9` | Not migrated. Admin re-adds the categories once; old orphan groups 8 and 9 stay in `SS_SPC_ProductsGroup` (vendor table, untouched) |
| Edit (pencil) on a chip added in the current session | Out of scope (separate vendor markup issue). Works after reload |

## Settings

None. The fix is always on while the plugin is installed. Uninstall to disable it.

## Permissions

None new. The page is already admin-protected by the vendor; the view component only emits a
static `<script>` tag.

## Localization Keys

None (no user-visible text). Plugin friendly name and description live in `plugin.json`.

## Migrations

None.

## Dependencies

- Core: `IWidgetPlugin`, `AdminWidgetZones.HeaderAfter`, `NopViewComponent`
- Other plugins: none (no `ProjectReference`; only the vendor page's DOM and URLs, read at runtime)
- NuGet: none

## Extension Seam

- [x] New plugin code only
- [x] Event consumer: `PageRenderingEvent` (published by `_AdminLayout`)
- [ ] ~~Widget zone `admin_header_after`~~ — dropped 2026-11-22: widgets render only when listed
  in `WidgetSettings.ActiveWidgetSystemNames`, so the script never loaded

## Planned Files (new plugin `src/Plugins/SuperMart.Plugin.Misc.VendorFixes/`)

- `SuperMart.Plugin.Misc.VendorFixes.csproj`, `plugin.json`, added to `src/SuperMart.sln`
- `VendorFixesPlugin.cs` (`BasePlugin`, `IWidgetPlugin`, `HideInWidgetList = true`)
- `VendorFixesDefaults.cs` (system name, route values, script path)
- `Components/SpcCategoryGroupsFixViewComponent.cs` + `Views/SpcCategoryGroupsFix.cshtml`
- `Content/Scripts/spc-category-groups-fix.js`
- `AGENTS.md` for the plugin, feature doc `src/contexts/features/feature-02-spc-category-groups-save-fix.md`,
  Features table row in root `AGENTS.md`, plugin inventory in `ARCHITECTURE.md`

## Open Questions

1. **Host plugin.** Recommended: new `SuperMart.Plugin.Misc.VendorFixes`, a home for this and future
   SevenSpikes workarounds that is independent of checkout. Alternative: add the widget zone to
   the existing `Kivvi.Plugin.Misc.Opc` (fewer files, but couples an admin vendor fix to the
   checkout plugin).

## Acceptance Criteria

- [ ] Add 3 categories in one session, then reload: all 3 chips show, in the same order
- [ ] With 2 saved categories, reload and add a 3rd: all 3 persist
- [ ] Remove one chip, then reload: only the removed one is gone
- [ ] Drag to reorder, then reload: the new order is kept
- [ ] The DB value has the form `c:g,c:g,c:g`
- [ ] The **Save** button keeps the full list
- [ ] No script tag on other admin pages
- [ ] No `SevenSpikes.*`, core or theme files modified
- [ ] Solution builds without new warnings
