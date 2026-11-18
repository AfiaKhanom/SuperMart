using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Seo;
using Nop.Core.Infrastructure;
using SkiaSharp;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Services;

/// <summary>
/// Converts new uploads to WebP before nopCommerce stores them, so a converted catalogue does not
/// slowly refill with PNGs.
///
/// Only the two entry points where a binary and a MIME type arrive are overridden; everything else is
/// inherited. Conversion never blocks an upload - on any failure the original bytes and MIME type are
/// passed through to base untouched.
///
/// UPGRADE NOTE: the constructor mirrors PictureService's exactly. That is the first thing to break
/// when nopCommerce is upgraded - compare it against
/// Nop.Services/Media/PictureService.cs before assuming a build error here is anything else.
/// </summary>
public class OverridenPictureService : PictureService
{
    #region Fields

    private readonly ImageOptimizerSettings _settings;

    #endregion

    #region Ctor

    public OverridenPictureService(IDownloadService downloadService,
        IHttpContextAccessor httpContextAccessor,
        ILogger logger,
        INopFileProvider fileProvider,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IRepository<Picture> pictureRepository,
        IRepository<PictureBinary> pictureBinaryRepository,
        IRepository<ProductPicture> productPictureRepository,
        ISettingService settingService,
        IUrlRecordService urlRecordService,
        IWebHelper webHelper,
        MediaSettings mediaSettings,
        ImageOptimizerSettings settings)
        : base(downloadService,
            httpContextAccessor,
            logger,
            fileProvider,
            productAttributeParser,
            productAttributeService,
            pictureRepository,
            pictureBinaryRepository,
            productPictureRepository,
            settingService,
            urlRecordService,
            webHelper,
            mediaSettings)
    {
        _settings = settings;
    }

    #endregion

    #region Utilities

    protected virtual int GetQuality()
    {
        if (_settings.Quality is > 0 and <= 100)
            return _settings.Quality;

        return _mediaSettings.DefaultImageQuality > 0 ? _mediaSettings.DefaultImageQuality : 80;
    }

    /// <summary>
    /// Re-encode to WebP, or return the input unchanged when it must not be converted.
    /// </summary>
    protected virtual (byte[] binary, string mimeType) TryConvert(byte[] pictureBinary, string mimeType)
    {
        if (!_settings.ConvertOnUpload)
            return (pictureBinary, mimeType);

        //the bulk converter and the restore action drive UpdatePictureAsync themselves and have
        //already decided what the stored format should be
        if (PictureConversionSuppression.IsSuppressed)
            return (pictureBinary, mimeType);

        if (pictureBinary == null || pictureBinary.Length == 0)
            return (pictureBinary, mimeType);

        //image/gif and image/svg+xml are absent from this list on purpose: decoding a gif keeps only
        //the first frame, and svg is vector
        if (!Array.Exists(ImageOptimizerDefaults.ConvertibleMimeTypes,
                candidate => string.Equals(candidate, mimeType, StringComparison.OrdinalIgnoreCase)))
            return (pictureBinary, mimeType);

        try
        {
            using var bitmap = SKBitmap.Decode(pictureBinary);
            if (bitmap == null)
                return (pictureBinary, mimeType);

            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Webp, GetQuality());
            if (data == null)
                return (pictureBinary, mimeType);

            var webpBytes = data.ToArray();

            if (_settings.SkipIfLarger && webpBytes.Length >= pictureBinary.Length)
                return (pictureBinary, mimeType);

            return (webpBytes, MimeTypes.ImageWebp);
        }
        catch
        {
            //an upload must never fail because of an optimisation
            return (pictureBinary, mimeType);
        }
    }

    #endregion

    #region Methods

    public override Task<Picture> InsertPictureAsync(byte[] pictureBinary, string mimeType, string seoFilename,
        string altAttribute = null, string titleAttribute = null,
        bool isNew = true, bool validateBinary = true)
    {
        var (binary, convertedMimeType) = TryConvert(pictureBinary, mimeType);

        return base.InsertPictureAsync(binary, convertedMimeType, seoFilename,
            altAttribute, titleAttribute, isNew, validateBinary);
    }

    public override Task<Picture> UpdatePictureAsync(int pictureId, byte[] pictureBinary, string mimeType,
        string seoFilename, string altAttribute = null, string titleAttribute = null,
        bool isNew = true, bool validateBinary = true)
    {
        var (binary, convertedMimeType) = TryConvert(pictureBinary, mimeType);

        return base.UpdatePictureAsync(pictureId, binary, convertedMimeType, seoFilename,
            altAttribute, titleAttribute, isNew, validateBinary);
    }

    #endregion
}
