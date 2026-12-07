# Feature 02 — Smart Product Collections category list save fix

> **Plugin:** `SuperMart.Plugin.Misc.VendorFixes`
> **Spec:** [spc-category-groups-save-fix-spec.md](../specs/spc-category-groups-save-fix-spec.md)
> **Since:** 2026-11-22

## What it does

On **Nop-Templates → Smart Product Collections → Category Product Collections**
(`/Admin/CategoriesProductCollectionsAdmin/Settings`), admins can now pick several categories and
all of them persist, in the order shown. Before this fix only one category survived a save.

## Why it was broken

The vendor setting `SmartProductCollectionsCategorySettings.CategoryGroupIds` stores
`categoryId:productGroupId,categoryId:productGroupId,...`. The vendor admin script that serializes
it has two bugs:

1. It skips categories rendered by the server (their `data-categoryid` sits on `span.sortable`, but
   the selector looks for a child span). Adding a category after a reload overwrites the saved ones.
2. It never writes the `,` separator. Example of a corrupt value found in the DB: `54:752:851:9`
   (meant to be `54:7,52:8,51:9`).

## How the fix works

- An `IConsumer<PageRenderingEvent>` appends `spc-category-groups-fix.js` to the footer only on
  that page. A widget zone is not used because widgets render only when they are listed in
  `WidgetSettings.ActiveWidgetSystemNames`.
- The script registers `$.ajaxPrefilter`. On the vendor's `SaveCategoryGroupIdsSetting` POST it
  replaces `categoryGroupIds` with a value rebuilt from every chip in display order (both markup
  shapes supported). Chips whose product group is still being created are skipped; the vendor
  resends once creation completes.
- On form submit (the **Save** button) it rewrites the hidden `#CategoryGroupIds` field the same way.

### Tab Builder "Add New" tab

Kendo 2024 rebuilds the tab `<li>` elements and drops `id="add-new-item-from-tabstrip-button"`, so
the vendor's click handler on the **Add New** tab never attaches and never sends `CreateGroupItem`,
so a category could never get a second tab. The script listens for Add New clicks in the capture
phase. If the vendor sent nothing, the script POSTs `CreateGroupItem` itself and reloads the Tab
Builder through the chip's pencil, so the server renders the new tab. The vendor's own success
handler crashes while inserting the tab under Kendo 2024 (tab saved but not shown), so after every
successful `CreateGroupItem`, vendor-sent or not, the Tab Builder is reloaded the same way. A prefilter on
`CreateGroupItem` fills `groupId` / `categoryId` from the active chip when the vendor sends 0.
Chips added in the current session get their ids copied onto `span.sortable`, which also fixes the
pencil for them.

### Custom Product Collections edit page

`/Admin/CustomProductCollectionsAdmin/UpdateProductsGroup/{id}` hosts the same Tab Builder and gets
the same fix. The group id comes from the page's hidden `#Id`. After a tab is created the page
reloads, so save top-form edits (title, widget zone, store, ...) before clicking **Add New**.

## Operational notes

- Existing corrupt values are not migrated. After installing, re-add the categories once on the page.
- Product groups created by earlier failed attempts stay in `SS_SPC_ProductsGroup` (vendor table,
  untouched).
- Remove this fix if a SmartProductCollections upgrade fixes the serializer. The fix is harmless if
  both run.
