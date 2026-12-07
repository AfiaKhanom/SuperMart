# Feature: Product Content Import (SuperLuna product info PDF)

> **Status:** Approved and applied to live on 2026-12-06. See [feature-03](../features/feature-03-product-content-import.md)
> **Owner plugin:** none. One-off catalog data change, applied through the stock admin product Excel import instead of the SQL script first proposed
> **Created:** 2026-12-06
> **Last Updated:** 2026-12-06

## Overview

Load product detail content from `SuperLuna-Product-Info.pdf` (120 entries, codes `KB-001`…`KB-116`)
into the existing catalog. Skin type moves from a messy specification attribute to a **Skin Type
category tree**. Benefits become a **specification**. Concern and Good For become **filterable
specifications**. Ingredients and How to Use go into the product's **Full description**.

## Source data

Each PDF entry: `Name — Size (KB-xxx)` then the fields Concern, Skin Type, Good For, INGREDIENTS,
Categories, Benefits, How to Use. Some fields are empty for some entries. The PDF's "Categories" field
(product type, for example "Serum / Ampoule") is **not used**: the store's product-type categories stay as they are.

## Field mapping

| PDF field | Target | Shape |
|---|---|---|
| Skin Type | Categories under a new parent **Skin Type** | product mapped to every matching child category (normalized, see lists) |
| Benefits | Spec attribute **Benefits** | `CustomHtmlText` (type 20): full text as HTML (`<ul><li>` for bulleted/numbered lines, `<p>` otherwise); shown on the Specifications tab; not filterable |
| Good For | Spec attribute **Good For** | `Option` (type 0), one mapping per normalized tag, AllowFiltering = 1, ShowOnProductPage = 1 |
| Concern | Spec attribute **Concern** | `Option` (type 0), one mapping per normalized value, AllowFiltering = 1, ShowOnProductPage = 1 |
| INGREDIENTS, How to Use | `Product.FullDescription` | `<h3>Ingredients</h3><p>…</p><h3>How to Use</h3>…` (wrapped lines rejoined, HTML-escaped) |
| Name, Size | match key only | product Name, ShortDescription, SKU, price **unchanged** |

## Normalized value lists

**Skin Type categories** (11 children of new parent "Skin Type", in this display order):
All Skin Types, Oily, Dry, Combination, Normal, Sensitive, Acne-Prone, Dull / Uneven Tone, Body, Lips, Hair & Scalp.

Rules: the PDF text is matched by keyword. "all skin" gives All Skin Types. "oily", "dry", "combination" and "normal" each give their own category.
"sensitive", "delicate" and "reactive" give Sensitive. "acne" and "blemish" give Acne-Prone. "dull" and "uneven tone" give Dull / Uneven Tone.
Text naming hair or scalp gives only Hair & Scalp, text naming lips gives only Lips, and text naming body gives only Body.
"Mature/aging" has no category of its own (KB-053 becomes All Skin Types).

**Concern** (17 options): Acne & Blemishes, Pores & Blackheads, Oiliness, Dryness & Dehydration,
Dullness, Dark Spots & Pigmentation, Uneven Skin Tone, Redness & Irritation, Damaged Barrier,
Rough Texture, Aging & Wrinkles, Sun Protection, Dark Circles, Hair Loss, Damaged Hair, Scalp Care,
Dry Lips.
Several PDF terms merge into one option:
- Melasma, freckles, PDL, acne scars and blemish marks all become Dark Spots & Pigmentation.
- UV damage becomes Sun Protection.
- Firmness and anti-aging become Aging & Wrinkles.
- On hair products, dryness, roughness and dullness become Damaged Hair. On lip products, dryness becomes Dry Lips.

**Good For** (17 options): Hydrating, Soothing, Brightening, Dark Spot Care, Acne Care, Oil Control,
Pore Care, Exfoliating, Anti-Aging, Barrier Care, Sun Protection, Deep Cleansing, Dark Circle Care,
Hair Care, Lip Care, Pregnancy Safe, Fungal Acne Safe.
Some PDF tags are dropped:
- Skin-type phrases such as "All Skin Types" or "Sensitive Skin". The Skin Type categories cover these.
- Teen skin, mature skin, slug, daily use, makeup base, lightweight, antioxidant.

## Database changes

1. Create parent category **Skin Type** and its 11 children with these settings:
   - Published = 1, IncludeInTopMenu = 0, ShowOnHomepage = 0.
   - Template 1, PageSize 12, page size options "12, 24, 48", same as the existing categories.
   - One `UrlRecord` slug each, for example `skin-type` and `skin-type-oily`.
2. Map the 91 matched products to their Skin Type children (`Product_Category_Mapping`).
3. Delete the old spec attribute **Skin type** (Id 7), its 44 options (Ids 61–104) and its 92 product mappings.
   - Checked: no SevenSpikes condition, Ajax Filters setting or other table references attribute 7.
4. Create spec attributes **Concern**, **Good For** and **Benefits**, with their options.
   - Benefits gets a single placeholder option, because nopCommerce stores custom HTML in `CustomValue` but still needs an option id.
5. Insert the spec mappings for the 91 products.
6. Overwrite `FullDescription` for the 91 products. It is empty for all of them today.

The script runs in one SQL transaction and is idempotent:
- Categories, attributes and options are created only if they do not already exist (matched by name and parent).
- Mappings are inserted with `NOT EXISTS`.
- `FullDescription` and the Benefits `CustomValue` are overwritten with deterministic content.

Re-running the script changes nothing. Restart the app afterwards, or clear the cache from Admin > Maintenance.

## Business Rules

1. Only the existing products are updated. No product is created or deleted.
2. An empty PDF field means that target is not written. These cases are listed below.
   - Concern and Good For are empty for KB-005 and KB-098.
   - Good For gives no tags for KB-043, KB-043-2, KB-077 and KB-078, because it lists only skin-type phrases.
3. The existing product-type categories, ShortDescription, name, price and pictures are untouched.
4. SKUs stay `SM-xxx`. The PDF's KB codes are not stored.

## Edge Cases

| Scenario | Expected behaviour |
|---|---|
| PDF entry has no matching product (29, list B) | Not imported. Listed for you to add the products later |
| Product has no PDF entry (1, list C) | Left unchanged. It loses its old Skin type spec, because the whole attribute is deleted |
| Size differs (g vs ml, or "1" vs 5 g) | Matched by name. Flagged in the Note column |
| Script run twice | No duplicates, same end state |

## Open decisions (defaults applied unless you say otherwise)

- **SKU 218 / SM-081.** "SKIN1004 Madagascar Centella Brightening Ampoule" is matched to **KB-088 Centella Tone Brightening Capsule Ampoule**, as the most likely PDF entry. KB-090 "Madagascar Centella Ampoule" and KB-113 "Tea-Trica" are the alternatives. **Please confirm.**
- **Skin Type in the mega menu.** The categories are created but not added to the SevenSpikes mega menu. You can add them yourself in Admin > Mega Menu.
- **SM-011 Body Wash.** It has no PDF entry, but could reuse KB-009 (Body Lotion) for Skin Type = Body only. Default: left unchanged.
- **Script location.** The script goes in `data-scripts/product-content-import/`. That folder holds the generator (`.py`), the parsed `entries.json` and the generated `product-content-import.sql`, so the import can be rebuilt.

## Acceptance Criteria

- [ ] The "Skin Type" parent has 11 published children. Product pages and category pages list products under them.
- [ ] The old "Skin type" spec attribute is gone. Concern and Good For appear in the Ajax Filters specification filter.
- [ ] The Specifications tab shows Benefits as formatted HTML for the 91 products.
- [ ] Full description shows Ingredients and How to Use for the 91 products.
- [ ] Running the script a second time reports 0 rows inserted.
- [ ] No core, vendor or theme file is modified.

## Dry-run match report
Matched: 91 PDF entries -> 91 products. Unmatched PDF entries: 29. Products with no PDF entry: 1.

### A. Matched products

| DB Id | SKU | PDF | Skin Type categories | Concern | Good For | Note |
|---|---|---|---|---|---|---|
| 138 | SM-001 | KB-109 | All Skin Types | Dryness & Dehydration, Dullness, Dark Spots & Pigmentation, Redness & Irritation, Rough Texture, Aging & Wrinkles | Hydrating, Brightening, Anti-Aging |  |
| 139 | SM-002 | KB-001-2 | Oily, Sensitive | Acne & Blemishes, Pores & Blackheads, Oiliness, Dryness & Dehydration, Redness & Irritation | Hydrating, Soothing, Acne Care, Oil Control |  |
| 140 | SM-003 | KB-001 | Oily, Sensitive | Acne & Blemishes, Pores & Blackheads, Oiliness, Dryness & Dehydration, Redness & Irritation | Hydrating, Soothing, Acne Care, Oil Control |  |
| 141 | SM-004 | KB-002 | Oily, Combination, Normal, Sensitive | Acne & Blemishes, Pores & Blackheads, Oiliness, Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Soothing, Brightening, Acne Care, Pore Care, Exfoliating, Barrier Care, Pregnancy Safe, Fungal Acne Safe |  |
| 142 | SM-005 | KB-002-2 | Oily, Combination, Normal, Sensitive | Acne & Blemishes, Pores & Blackheads, Oiliness, Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Soothing, Brightening, Acne Care, Pore Care, Exfoliating, Barrier Care, Pregnancy Safe, Fungal Acne Safe |  |
| 143 | SM-006 | KB-003 | All Skin Types | Pores & Blackheads, Oiliness | Oil Control, Deep Cleansing |  |
| 144 | SM-007 | KB-005 | All Skin Types | — | — |  |
| 145 | SM-008 | KB-006-2 | Oily, Combination, Dull / Uneven Tone | Dark Spots & Pigmentation, Uneven Skin Tone | Brightening, Dark Spot Care |  |
| 146 | SM-009 | KB-006 | Oily, Combination, Dull / Uneven Tone | Dark Spots & Pigmentation, Uneven Skin Tone | Brightening, Dark Spot Care |  |
| 147 | SM-010 | KB-009 | Body | Dryness & Dehydration, Dullness, Uneven Skin Tone, Redness & Irritation | Hydrating, Soothing, Brightening |  |
| 149 | SM-012 | KB-011-2 | Dull / Uneven Tone | Dark Spots & Pigmentation, Uneven Skin Tone | Brightening, Dark Spot Care, Exfoliating | name: Boosting vs Booster |
| 150 | SM-013 | KB-011 | Dull / Uneven Tone | Dark Spots & Pigmentation, Uneven Skin Tone | Brightening, Dark Spot Care, Exfoliating | name: Boosting vs Booster |
| 151 | SM-014 | KB-012 | Dull / Uneven Tone | Oiliness, Dryness & Dehydration, Dullness, Uneven Skin Tone, Redness & Irritation | Hydrating, Soothing, Dark Spot Care, Barrier Care |  |
| 152 | SM-015 | KB-013-2 | Dull / Uneven Tone | Pores & Blackheads, Oiliness, Dullness, Uneven Skin Tone, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Brightening, Dark Spot Care |  |
| 153 | SM-016 | KB-013 | Dull / Uneven Tone | Pores & Blackheads, Oiliness, Dullness, Uneven Skin Tone, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Brightening, Dark Spot Care |  |
| 154 | SM-017 | KB-014 | Dull / Uneven Tone | Dryness & Dehydration, Dullness, Dark Spots & Pigmentation, Aging & Wrinkles | Hydrating, Brightening, Dark Spot Care, Anti-Aging |  |
| 155 | SM-018 | KB-015 | All Skin Types, Dry, Normal | Dryness & Dehydration, Aging & Wrinkles | Hydrating, Brightening, Anti-Aging |  |
| 156 | SM-019 | KB-017 | All Skin Types, Dry, Dull / Uneven Tone | Dryness & Dehydration, Uneven Skin Tone | Hydrating, Brightening |  |
| 157 | SM-020 | KB-018 | All Skin Types, Sensitive | Acne & Blemishes | Hydrating, Brightening, Acne Care, Oil Control, Pore Care |  |
| 158 | SM-021 | KB-020 | All Skin Types, Oily, Combination | Acne & Blemishes, Oiliness | Hydrating, Oil Control, Anti-Aging | PDF has no size |
| 159 | SM-022 | KB-021 | All Skin Types, Oily, Dry, Combination | Dryness & Dehydration, Damaged Barrier, Sun Protection | Hydrating, Soothing, Barrier Care, Sun Protection |  |
| 160 | SM-023 | KB-022 | Dry, Combination | Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture, Sun Protection | Hydrating, Sun Protection |  |
| 161 | SM-024 | KB-023 | All Skin Types | Dryness & Dehydration, Aging & Wrinkles | Hydrating, Brightening, Anti-Aging |  |
| 162 | SM-025 | KB-025 | Lips | Dry Lips | Exfoliating, Lip Care | PDF size '1' vs DB 5 g |
| 163 | SM-026 | KB-028 | Oily, Combination, Dull / Uneven Tone | Pores & Blackheads, Dullness, Dark Spots & Pigmentation, Uneven Skin Tone, Redness & Irritation | Dark Spot Care, Pore Care |  |
| 164 | SM-027 | KB-029 | All Skin Types, Dry | Pores & Blackheads, Dark Spots & Pigmentation, Uneven Skin Tone, Rough Texture, Aging & Wrinkles | Pore Care, Anti-Aging | THE-A vs The Vita A |
| 165 | SM-028 | KB-030 | All Skin Types, Dull / Uneven Tone | Dullness | Hydrating, Brightening |  |
| 166 | SM-029 | KB-033 | All Skin Types | Dryness & Dehydration, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Soothing, Brightening, Exfoliating, Barrier Care, Pregnancy Safe | DB adds '(Tub)' |
| 167 | SM-030 | KB-034 | All Skin Types | Dryness & Dehydration, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Soothing, Brightening, Exfoliating, Barrier Care, Pregnancy Safe |  |
| 168 | SM-031 | KB-035 | Oily, Dry, Combination, Normal, Sensitive | Oiliness, Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture, Sun Protection | Hydrating, Soothing, Brightening, Pregnancy Safe, Fungal Acne Safe |  |
| 169 | SM-032 | KB-035-2 | Oily, Dry, Combination, Normal, Sensitive | Oiliness, Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture, Sun Protection | Hydrating, Soothing, Brightening, Pregnancy Safe, Fungal Acne Safe |  |
| 170 | SM-033 | KB-036 | All Skin Types | Acne & Blemishes, Pores & Blackheads, Oiliness | Acne Care, Oil Control, Pore Care, Exfoliating |  |
| 171 | SM-034 | KB-036-2 | All Skin Types | Acne & Blemishes, Pores & Blackheads, Oiliness | Acne Care, Oil Control, Pore Care, Exfoliating |  |
| 172 | SM-035 | KB-039 | All Skin Types | Acne & Blemishes, Oiliness, Dullness, Redness & Irritation | Exfoliating |  |
| 173 | SM-036 | KB-040 | Oily, Combination | Oiliness, Dryness & Dehydration, Redness & Irritation | Oil Control |  |
| 174 | SM-037 | KB-041 | Oily, Combination, Acne-Prone | Acne & Blemishes, Pores & Blackheads, Oiliness | Acne Care, Oil Control |  |
| 175 | SM-038 | KB-042 | Dull / Uneven Tone | Dark Spots & Pigmentation | Hydrating, Brightening, Anti-Aging | Melanope vs Melape |
| 176 | SM-039 | KB-043 | Dry | Dryness & Dehydration, Dullness, Aging & Wrinkles | — | PDF 100 ml vs DB 100 g |
| 177 | SM-040 | KB-043-2 | Dry | Dryness & Dehydration, Dullness, Aging & Wrinkles | — |  |
| 178 | SM-041 | KB-044 | Dry, Sensitive | Dryness & Dehydration | Hydrating, Barrier Care |  |
| 179 | SM-042 | KB-045 | Combination, Sensitive, Acne-Prone | Acne & Blemishes, Dark Spots & Pigmentation, Uneven Skin Tone | Hydrating, Acne Care, Barrier Care |  |
| 180 | SM-043 | KB-045-2 | Combination, Sensitive, Acne-Prone | Acne & Blemishes, Dark Spots & Pigmentation, Uneven Skin Tone | Hydrating, Acne Care, Barrier Care |  |
| 181 | SM-044 | KB-046 | Dull / Uneven Tone | Dullness, Dark Spots & Pigmentation, Uneven Skin Tone | Soothing, Brightening, Dark Spot Care |  |
| 182 | SM-045 | KB-047 | All Skin Types | Dryness & Dehydration, Dullness, Sun Protection | Hydrating, Soothing, Brightening, Sun Protection |  |
| 183 | SM-046 | KB-050 | Dry, Combination, Dull / Uneven Tone | Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture, Sun Protection | Hydrating, Brightening |  |
| 184 | SM-047 | KB-050-2 | Dry, Combination, Dull / Uneven Tone | Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture, Sun Protection | Hydrating, Brightening |  |
| 185 | SM-048 | KB-052 | Sensitive | Dryness & Dehydration, Redness & Irritation, Sun Protection | Hydrating, Soothing |  |
| 186 | SM-049 | KB-051 | Oily, Sensitive, Acne-Prone | Acne & Blemishes, Pores & Blackheads, Oiliness | Hydrating, Soothing, Acne Care |  |
| 187 | SM-050 | KB-053 | All Skin Types | Acne & Blemishes, Dark Spots & Pigmentation, Rough Texture, Aging & Wrinkles | Brightening, Pore Care, Exfoliating, Anti-Aging |  |
| 188 | SM-051 | KB-054 | Lips | Dry Lips | Exfoliating, Lip Care |  |
| 189 | SM-052 | KB-055 | All Skin Types | Dryness & Dehydration, Dullness, Aging & Wrinkles | Brightening, Dark Spot Care, Dark Circle Care | PDF 12 g vs DB 30 ml; DB name adds 'Eye Cream' |
| 190 | SM-053 | KB-056 | Oily, Dry, Combination | Dryness & Dehydration, Dullness, Aging & Wrinkles | Hydrating, Brightening, Anti-Aging | PDF g vs DB ml |
| 191 | SM-054 | KB-057 | Oily, Dry, Combination, Sensitive | Dullness, Dark Spots & Pigmentation, Uneven Skin Tone, Aging & Wrinkles | Brightening, Dark Spot Care |  |
| 192 | SM-055 | KB-058 | Oily, Dry, Combination, Sensitive | Acne & Blemishes, Dullness, Dark Spots & Pigmentation, Uneven Skin Tone | Soothing, Brightening, Dark Spot Care, Exfoliating |  |
| 193 | SM-056 | KB-059 | Oily, Dry, Combination, Sensitive | Acne & Blemishes, Dullness, Dark Spots & Pigmentation, Uneven Skin Tone | Hydrating, Brightening, Dark Spot Care | PDF g vs DB ml |
| 194 | SM-057 | KB-060 | Oily, Dry, Combination, Sensitive | Acne & Blemishes, Dullness, Dark Spots & Pigmentation, Uneven Skin Tone | Hydrating, Brightening, Dark Spot Care, Exfoliating |  |
| 195 | SM-058 | KB-061 | Dry, Combination | Dryness & Dehydration, Dullness, Uneven Skin Tone, Aging & Wrinkles | Hydrating, Brightening, Dark Spot Care, Anti-Aging |  |
| 196 | SM-059 | KB-062 | Dry, Combination | Dryness & Dehydration, Dullness, Uneven Skin Tone, Aging & Wrinkles | Hydrating, Brightening, Anti-Aging |  |
| 197 | SM-060 | KB-063 | Oily, Dry, Combination, Sensitive | Acne & Blemishes, Dark Spots & Pigmentation, Uneven Skin Tone | Soothing, Dark Spot Care | PDF g vs DB ml |
| 198 | SM-061 | KB-064 | Oily, Dry, Combination, Sensitive | Acne & Blemishes, Dark Spots & Pigmentation, Uneven Skin Tone | Hydrating, Brightening, Dark Spot Care |  |
| 199 | SM-062 | KB-065 | All Skin Types, Oily, Dry, Combination | Pores & Blackheads, Oiliness, Rough Texture | Hydrating, Oil Control, Pore Care | PDF g vs DB ml |
| 200 | SM-063 | KB-066 | Oily, Combination | Oiliness, Sun Protection | Hydrating, Soothing |  |
| 201 | SM-064 | KB-067 | All Skin Types | Pores & Blackheads, Oiliness, Dullness, Dark Spots & Pigmentation, Redness & Irritation, Sun Protection | Oil Control, Sun Protection |  |
| 202 | SM-065 | KB-068 | All Skin Types | Dryness & Dehydration, Dullness, Dark Spots & Pigmentation, Rough Texture, Aging & Wrinkles, Sun Protection | Hydrating, Soothing, Sun Protection |  |
| 203 | SM-066 | KB-069 | Oily, Combination | Uneven Skin Tone | Dark Spot Care |  |
| 204 | SM-067 | KB-070 | All Skin Types | Sun Protection | Sun Protection |  |
| 205 | SM-068 | KB-071 | All Skin Types, Oily, Dry, Combination, Sensitive, Acne-Prone | Dark Spots & Pigmentation | Brightening, Dark Spot Care |  |
| 206 | SM-069 | KB-072 | All Skin Types | Oiliness, Redness & Irritation, Aging & Wrinkles | Oil Control, Sun Protection | PDF g vs DB ml |
| 207 | SM-070 | KB-073 | Dry, Sensitive | Acne & Blemishes, Pores & Blackheads, Oiliness, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Brightening, Barrier Care |  |
| 208 | SM-071 | KB-074 | Dry, Sensitive | Acne & Blemishes, Dryness & Dehydration, Redness & Irritation | Hydrating, Soothing | PDF adds 'Renewal' |
| 209 | SM-072 | KB-075 | Hair & Scalp | Damaged Hair | Hair Care | PDF adds 'Original' |
| 210 | SM-073 | KB-077 | Dry, Sensitive | Dryness & Dehydration, Dullness, Redness & Irritation, Rough Texture | — |  |
| 211 | SM-074 | KB-078 | All Skin Types, Sensitive | Pores & Blackheads, Dryness & Dehydration, Aging & Wrinkles, Sun Protection | — |  |
| 212 | SM-075 | KB-079 | Hair & Scalp | Damaged Hair | Hair Care | PDF adds 'Hair' |
| 213 | SM-076 | KB-080 | Hair & Scalp | Damaged Hair | Hair Care | DB adds 'Essence' |
| 214 | SM-077 | KB-082 | Hair & Scalp | Damaged Hair, Scalp Care | Hair Care |  |
| 215 | SM-078 | KB-083 | Oily, Combination, Normal | Dryness & Dehydration | Hydrating, Exfoliating | PDF g vs DB ml |
| 216 | SM-079 | KB-084 | All Skin Types | Oiliness | Soothing, Deep Cleansing |  |
| 217 | SM-080 | KB-087 | Oily, Combination | Acne & Blemishes, Pores & Blackheads, Oiliness, Dullness, Redness & Irritation, Rough Texture | Soothing, Pore Care, Exfoliating |  |
| 218 | SM-081 | KB-088 | Dry, Combination, Normal | Dryness & Dehydration, Dullness, Uneven Skin Tone, Redness & Irritation, Rough Texture | Soothing, Brightening | PDF 'Centella Tone Brightening Capsule Ampoule' vs DB 'Madagascar Centella Brightening Ampoule' - CONFIRM |
| 219 | SM-082 | KB-091 | Dry, Normal, Sensitive | Dryness & Dehydration, Dullness, Redness & Irritation, Rough Texture | Hydrating, Oil Control, Sun Protection |  |
| 220 | SM-083 | KB-092 | All Skin Types, Sensitive, Acne-Prone | Acne & Blemishes, Oiliness, Dryness & Dehydration, Dullness, Dark Spots & Pigmentation, Redness & Irritation, Rough Texture, Aging & Wrinkles, Sun Protection | Hydrating, Sun Protection |  |
| 221 | SM-084 | KB-093 | Dry, Combination, Normal | Pores & Blackheads, Oiliness | Hydrating, Soothing, Exfoliating |  |
| 222 | SM-085 | KB-085 | Oily, Combination, Sensitive | Pores & Blackheads, Oiliness, Dullness, Redness & Irritation | Soothing, Pore Care |  |
| 223 | SM-086 | KB-097 | Dry | Dryness & Dehydration, Dullness, Redness & Irritation, Damaged Barrier, Rough Texture | Hydrating, Soothing, Barrier Care |  |
| 224 | SM-087 | KB-099 | All Skin Types | Pores & Blackheads, Oiliness, Dullness | Hydrating, Brightening, Deep Cleansing |  |
| 225 | SM-088 | KB-098 | Dull / Uneven Tone | — | — | DB adds 'Light' |
| 226 | SM-089 | KB-100 | All Skin Types | Dryness & Dehydration, Uneven Skin Tone, Rough Texture | Brightening, Dark Spot Care, Exfoliating |  |
| 227 | SM-090 | KB-101 | Hair & Scalp | Hair Loss | Hair Care | DB adds 'Hair' |
| 228 | SM-091 | KB-102 | All Skin Types | Pores & Blackheads, Oiliness, Dryness & Dehydration, Dullness, Rough Texture | Brightening, Acne Care, Exfoliating, Barrier Care |  |
| 229 | SM-092 | KB-007 | All Skin Types | Dark Spots & Pigmentation, Uneven Skin Tone, Aging & Wrinkles, Dark Circles | Brightening, Dark Spot Care |  |

### B. PDF entries with no product (not imported)

| PDF | Name | Size |
|---|---|---|
| KB-003-2 | Anua Heartleaf Pore Control Cleansing Oil | 20 ml |
| KB-004 | Anua Heartleaf Quercetinol Pore Deep Cleansing Foam | 150 ML |
| KB-004-2 | Anua Heartleaf Quercetinol Pore Deep Cleansing Foam | 25 ml |
| KB-008 | W. Skin Laboratory A.M Cream | 50 ml |
| KB-019 | Beauty of Joseon Green Plum Refreshing Cleanser | 100 ml |
| KB-024 | Care:Nel Anti-Melasma Cica Intensive Serum | 30 ml |
| KB-026 | Care:Nel Derma Alpha Arbutin Glutathione Whitening Cream | 45 ml |
| KB-027 | Care:Nel High Intensity Anti Hair Loss Scalp Tonic | 150 ml |
| KB-031 | Cos De BAHA Azelaic Acid 10% Serum (AZ) | 30 ml |
| KB-032 | Cos De BAHA Hydroquinone Brightening Serum (HB) | 30 ml |
| KB-037 | COSRX Aloe 54.2 Aqua Tone Up Sunscreen SPF50+ PA++ | 50 ml |
| KB-048 | HTS Anti Hair Loss Scalp Tonic | 150 ml |
| KB-049 | I'm From (Black) Rice Toner | 150 ml |
| KB-049-2 | I'm From (Black) Rice Toner | 30 ML |
| KB-081 | Shiseido Fino Premium Touch Hair Oil | 70 ml |
| KB-090 | SKIN1004 Madagascar Centella Ampoule | 30 ML |
| KB-103 | 3W Clinic Anti-Wrinkle Snail Eye Cream | 40 ml |
| KB-104 | 3W Clinic Avocado Cleansing Foam | 100 ml |
| KB-105 | 3W Clinic Black Pearl Eye Cream | 40 ml |
| KB-106 | 3W Clinic Collagen Cleansing Foam | 100 ml |
| KB-107 | 3W Clinic Green Tea Cleansing Foam | 100 ml |
| KB-108 | 3W Clinic Honey Eye Cream | 40 ml |
| KB-110 | 3W Clinic Rose Eye Cream | 40 ml |
| KB-111 | 3W Clinic Rose Water Cleansing Foam | 100 ml |
| KB-112 | 3W Clinic Snail Cleansing Foam Facewash | 100 ml |
| KB-113 | SKIN1004 Madagascar Centella Tea-Trica Relief Ampoule | 30 ml |
| KB-114 | COSRX Ultra Light Invisible Sunscreen | 50 ml |
| KB-115 | OMI Brotherhood Sun Bears Active Protect Cool Sunscreen | 30 g |
| KB-116 | Nature Republic Real Nature Chamomile Sheet Mask | 1 pc |

### C. Products with no PDF entry (left unchanged)

| DB Id | SKU | Name |
|---|---|---|
| 148 | SM-011 | APLB Glutathione Niacinamide Body Wash 300 ml |

