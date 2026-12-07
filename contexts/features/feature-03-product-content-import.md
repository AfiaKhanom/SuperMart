# Feature 03: Product Content Import (Skin Type categories, Concern / Good For / Benefits specs)

> Spec: [product-content-import-spec.md](../specs/product-content-import-spec.md)
> Applied: live (esupermart.com.bd) on 2026-12-06. Catalog data only: no code, no plugin, no schema change.

## What it is

The product detail content from the supplier PDF (`SuperLuna-Product-Info.pdf`) was loaded into 91 of
the 92 products, which are matched by name and size. The full match report is in the spec. The PDF data was split as follows:

| Content | Where it lives | Notes |
|---|---|---|
| Skin type | Categories under **Skin Type** (Id 56). Children 57 to 67: All Skin Types, Oily, Dry, Combination, Normal, Sensitive, Acne-Prone, Dull / Uneven Tone, Body, Lips, Hair & Scalp | Published, not in the top menu, no ACL or store limits. Slugs are `skin-type-<name>` |
| Concern | Spec attribute **Concern** (Id 8), 17 options (105–121) | Option type, filterable, shown on the product page, display order 2 |
| Good For | Spec attribute **Good For** (Id 9), 17 options (122–138) | Option type, filterable, display order 3 |
| Benefits | Spec attribute **Benefits** (Id 10), one placeholder option (139) | Custom HTML text. The text lives in the mapping's `CustomValue`. Not filterable, display order 4 |
| Ingredients, How to Use | `Product.FullDescription` | `<h3>` sections |

The product-type categories, names, short descriptions, prices and pictures were not changed.

## How it was applied

All of it went through the stock admin, so live Ids came from live:

1. The categories and the spec attributes with their options were created with the admin forms.
2. The products were exported to Excel (Catalog > Products > Export).
3. The new categories and spec rows were added to the export, and the picture columns were blanked so the images were not re-imported.
4. The file was imported back (Catalog > Products > Import). Products are matched by SKU.

Things to know about the stock product import (4.70) if this is done again:
- A `Categories` cell **replaces** the product's category list. Existing categories have to be kept in the cell.
- A space after `;` in `Categories` makes the import skip that category silently. Category Ids are accepted.
- Option-type spec rows need the live option Id. Custom-HTML rows need only the attribute.
- A spec row is matched to an existing mapping by product and option, so re-importing updates and does not duplicate.
- Side effect: `OverriddenGiftCardAmount` goes from null to 0 on the imported products. It is harmless for non-gift-card products.

## Campaign prices (NOOR campaign, applied 2026-12-06)

Source: `SuperLuna NOOR Campaign Price (05.12.2026).pdf`. It has the same KB codes as the content PDF, so the
same KB-to-product match was used. 90 products went from price 0 to:
- `Price` = the "After Disc." price
- `OldPrice` = the "Regular Selling Price", which the storefront shows struck through

Stock was not changed. Not priced: SM-046 (KB-050, the PDF price is 0) and SM-011 (no PDF entry). They still show 0.
When the campaign ends, set `Price` back to the regular price and `OldPrice` to 0.

Import gotcha: re-importing an export with the `Categories` column **fails** with "Categories with the following
names and/or IDs don't exist: Body, Lips, Hair & Scalp". The whole file is rejected and nothing is saved. Remove the
`Categories` column when you are not changing categories; a missing column is skipped.

## Open items

- The old spec attribute **Skin type** (Id 7, 44 options) is **still on live**. It was kept because no
  database backup was confirmed before the run. Delete it in Admin > Catalog > Attributes >
  Specification attributes once the new categories have been checked.
- SM-081 is matched to PDF entry KB-088 (Tone Brightening Capsule Ampoule). This is not confirmed yet.
- SM-007 (KB-005) and SM-088 (KB-098) have no Concern or Good For in the PDF. SM-007 also has no Benefits.
- SM-011 (Body Wash) has no PDF entry.
- 29 PDF entries have no product in the store (listed in the spec).
- Skin Type is not in the SevenSpikes mega menu. Add it in Admin > Mega Menu if wanted.
- The local database does not have this content yet.
