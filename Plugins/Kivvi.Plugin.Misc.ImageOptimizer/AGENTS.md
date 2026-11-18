# Kivvi.Plugin.Misc.ImageOptimizer — agent notes

> Spec: [`webp-image-conversion-spec.md`](../../contexts/specs/webp-image-conversion-spec.md)
> Feature: [`feature-07-webp-image-delivery.md`](../../contexts/features/feature-07-webp-image-delivery.md)

Serves WebP copies of nopCommerce's product thumbnails to browsers that support them. Originals are
never modified.

## This plugin has two halves that behave very differently

| Half | What it touches | Reversible |
|---|---|---|
| **Delivery** — `WebpImageService`, middleware, `KivviPicture` | Only adds files under `images/webp-cache`. Originals and core's thumbs are read-only | Yes, by unticking `Enabled` |
| **Conversion** — `PictureConversionService`, `OverridenPictureService` | **Replaces the stored picture and updates `Picture.MimeType` in the database** | Only via `images/webp-originals`, and only while `KeepOriginals` is on |

A converted picture has **no non-WebP version left**. The `<picture>` fallback stops protecting it,
because there is nothing to fall back to. Do not describe the two halves as if they carry the same
risk.

## The one thing to understand before changing anything here

**WebP is served from its own url. It is never negotiated on the url of the original.**

The obvious design — middleware that reads `Accept: image/webp` and returns different bytes from the
same url — was measured and rejected. Production images are edge-cached by Cloudflare for a year
(`cache-control: public, max-age=31536000`, `cf-cache-status` present, no `Vary`). Two payloads on
one url need `Vary: Accept` honoured by every cache in the path; Cloudflare honours
`Vary: Accept-Encoding` and does not vary on `Accept`, so whichever variant the edge saw first would
be pinned for every visitor for a year.

So the browser chooses, from `<source type="image/webp">`. **Do not add a `Vary` header and do not
add `Accept` sniffing.** Both would reintroduce the bug this design exists to avoid.

## Layout

```
Areas/Admin/Controllers/ImageOptimizerController.cs   settings, pre-generate, clear cache
Areas/Admin/Models/ConfigurationModel.cs
Areas/Admin/Views/ImageOptimizer/Configure.cshtml
Components/KivviPictureViewComponent.cs               renders one image
Infrastructure/PictureCacheEventConsumer.cs           purges copies when a Picture changes
Infrastructure/PluginNopStartup.cs                    DI + middleware, Order 150
Infrastructure/ViewLocationExpander.cs
Infrastructure/WebpImageMiddleware.cs                 first-request generation
Models/PictureModel.cs
Services/WebpImageService.cs                          all the real work
Views/Shared/Components/KivviPicture/Default.cshtml   the <picture> markup
ImageOptimizerDefaults.cs                             every constant
ImageOptimizerPermissionProvider.cs                   ManageKivviImageOptimizer
ImageOptimizerPlugin.cs
ImageOptimizerSettings.cs
```

No entity, no migration, no table.

## Extension seams

| Seam | Where | Note |
|---|---|---|
| Request middleware | `WebpImageMiddleware`, registered at `Order => 150` | **After** static files (Order 99), **before** routing (Order 400) |
| Event consumers | `PictureCacheEventConsumer` | `EntityUpdatedEvent<Picture>`, `EntityDeletedEvent<Picture>` |
| View component | `KivviPicture` | Callers probe it with `IViewComponentSelector` and fall back |
| `IViewLocationExpander` | `ViewLocationExpander` | Adds only this plugin's folders |

| DI override | `OverridenPictureService`, registered by `PictureServiceStartup` at `Order => 3000` | **Upload conversion only.** Must be 3000+: core registers `IPictureService` in `Nop.Web.Framework`'s `NopStartup` at Order 2000, and the last registration wins |

### The two startups are separate on purpose

`PluginNopStartup` is Order **150** so its middleware lands between static files and routing.
`PictureServiceStartup` is Order **3000** so its DI override lands after core's registration. One
class cannot be both, because `INopStartup.Order` drives `ConfigureServices` and `Configure` together.

### Upgrade risk lives in exactly one file

`OverridenPictureService`'s constructor mirrors `PictureService`'s argument list. That is the first
thing to break on a nopCommerce upgrade — compare it against `Nop.Services/Media/PictureService.cs`
before assuming a build error there is anything else. The delivery half has no such dependency.

### Why conversion has to be suppressible

`PictureConversionService` drives `IPictureService.UpdatePictureAsync` itself, and with
`ConvertOnUpload` on the override would act on those calls too. For restore that is a correctness
bug, not a nuisance: putting a PNG back would immediately re-encode it to WebP and the restore would
silently do nothing. `PictureConversionSuppression` is an `AsyncLocal` flag both methods set around
their work — `AsyncLocal` so it follows one request's async flow and cannot leak into a concurrent
upload.

## Why the middleware runs after static files

`StaticFileMiddleware` serves a file when it finds one and calls `next()` when it does not. So a
cached copy is served by the static pipeline with no plugin code involved, and only a cache miss
reaches `WebpImageMiddleware` — once per image, ever. Moving this middleware earlier would put plugin
code in the path of every image request for no benefit.

## Security boundary

`WebpImageService.IsSafeFileName` is the whole of it. The file name arrives from the url and is used
to open a file, so it is **rejected** rather than normalised when it contains `..`, any directory
separator, any invalid file-name character, or is not already a bare file name. Normalising is where
path-traversal bugs come from. Keep it that way; if a change needs subdirectories, add an allow-list,
do not relax this check.

## File naming

A copy keeps the whole source name and appends `.webp`:

```
0001374_busy-book_440.png  ->  0001374_busy-book_440.png.webp
```

Replacing the extension instead would collide whenever a `.png` and a `.jpg` thumb share a base name,
and would lose the record of which source the copy came from.

## What is never converted

- `.gif` — `SKBitmap.Decode` keeps only the first frame, so animation would be silently lost
- `.svg` — vector; core skips it for resizing too
- Picture ids in `ExcludedPictureIds`, seeded with **1324** (the store logo: 1442x800, 314 KB, flat
  colour and text — the worst case for lossy WebP)
- Anything whose WebP comes out no smaller than its source, when `SkipIfLarger` is on

## What "the name changes in the database" actually means

A thumbnail's file name is **derived, never stored**. `PictureService.GetPictureUrlAsync` builds it as
`{pictureId:0000000}_{seoFilename}_{size}.{extension}`, and the extension comes from
`Picture.MimeType`. The stored original is `{pictureId:0000000}_0.{extension}` from the same source.

So converting a picture means setting `Picture.MimeType = "image/webp"` — and every file name derived
from it changes as a consequence. There is no file-name column to update.

`PictureConversionService` calls `IPictureService.UpdatePictureAsync(..., isNew: true, ...)`, which:

- writes the new `{id}_0.webp`
- sets `MimeType` on the row
- marks the picture new, so core deletes its stale thumbs on the next request and regenerates them
  as `.webp`

Two things core does **not** do, which the converter handles itself:

1. It only deletes old thumbs when `SeoFilename` changes (`PictureService.cs:963`), which a
   conversion does not touch — hence `isNew: true`
2. It never deletes the previous original, so `{id}_0.png` would be orphaned — hence the move to
   `images/webp-originals`

## Cache invalidation

Thumb file names are deterministic — `{pictureId:0000000}_{seoName}_{size}.{ext}` — so replacing a
product photo does **not** change the url. Core deletes its own thumbs and knows nothing about this
plugin, so `PictureCacheEventConsumer` deletes `{pictureId:0000000}*.webp`. Without it the previous
image would keep being served for a year.

Saving settings also clears the whole cache: quality and the exclusion lists are baked into the
generated files.

## Constraints

- **Azure blob storage**: `InstallAsync` throws when `AzureBlobConfig.Enabled` is true. Thumbs are
  not on local disk in that mode, so every lookup would miss and the `<img>` fallback would hide it
  completely — a plugin that silently does nothing is worse than one that refuses to install.
- **`Enabled` defaults to false.** Installing changes nothing until it is switched on, and switching
  it off reverts every image on the next request.

## Callers

`Themes/Pacific/Views/Shared/_ProductBox.cshtml` invokes `KivviPicture` behind an
`IViewComponentSelector` probe, so the theme renders correctly whether this plugin is installed,
uninstalled or switched off. Any new caller should use the same probe.
