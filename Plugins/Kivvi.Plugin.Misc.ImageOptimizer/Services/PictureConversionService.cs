using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Nop.Core;
using Nop.Core.Domain.Media;
using Nop.Core.Infrastructure;
using Nop.Services.Logging;
using Nop.Services.Media;
using SkiaSharp;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Services;

/// <summary>
/// Rewrites stored pictures to WebP.
///
/// Unlike <see cref="WebpImageService"/>, which only ever adds files beside the originals, this
/// replaces the stored image and changes the database row. After a picture is converted there is no
/// PNG or JPEG left for a browser to fall back to - the &lt;picture&gt; fallback stops protecting it.
/// Pre-conversion files are kept under <see cref="ImageOptimizerDefaults.OriginalsBackupDirectory"/>
/// so a run can be undone.
/// </summary>
public class PictureConversionService : IPictureConversionService
{
    #region Fields

    private readonly ILogger _logger;
    private readonly INopFileProvider _fileProvider;
    private readonly IPictureService _pictureService;
    private readonly IWebpImageService _webpImageService;
    private readonly ImageOptimizerSettings _settings;
    private readonly MediaSettings _mediaSettings;

    #endregion

    #region Ctor

    public PictureConversionService(ILogger logger,
        INopFileProvider fileProvider,
        IPictureService pictureService,
        IWebpImageService webpImageService,
        ImageOptimizerSettings settings,
        MediaSettings mediaSettings)
    {
        _logger = logger;
        _fileProvider = fileProvider;
        _pictureService = pictureService;
        _webpImageService = webpImageService;
        _settings = settings;
        _mediaSettings = mediaSettings;
    }

    #endregion

    #region Utilities

    protected virtual string GetImagesPath()
    {
        return _fileProvider.GetAbsolutePath(ImageOptimizerDefaults.ImagesDirectory);
    }

    protected virtual string GetBackupPath()
    {
        return _fileProvider.GetAbsolutePath(ImageOptimizerDefaults.OriginalsBackupDirectory);
    }

    protected virtual int GetQuality()
    {
        if (_settings.Quality is > 0 and <= 100)
            return _settings.Quality;

        return _mediaSettings.DefaultImageQuality > 0 ? _mediaSettings.DefaultImageQuality : 80;
    }

    /// <summary>
    /// nopCommerce stores the original as "{pictureId:0000000}_0.{extension}" (SavePictureInFileAsync)
    /// </summary>
    protected virtual async Task<string> GetOriginalFileNameAsync(Picture picture)
    {
        var extension = await _pictureService.GetFileExtensionFromMimeTypeAsync(picture.MimeType);

        return $"{picture.Id:0000000}_0.{extension}";
    }

    protected virtual bool IsConvertibleMimeType(string mimeType)
    {
        return ImageOptimizerDefaults.ConvertibleMimeTypes
            .Contains(mimeType, StringComparer.OrdinalIgnoreCase);
    }

    protected virtual bool IsExcluded(Picture picture)
    {
        if (string.IsNullOrWhiteSpace(_settings.ExcludedPictureIds))
            return false;

        return _settings.ExcludedPictureIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.TryParse(value, out var id) ? id : 0)
            .Contains(picture.Id);
    }

    #endregion

    #region Methods

    public virtual async Task<PictureConversionResult> ConvertAsync(int batchSize)
    {
        var result = new PictureConversionResult();

        var pictures = await _pictureService.GetPicturesAsync();
        var imagesPath = GetImagesPath();
        var backupPath = GetBackupPath();

        //this method decides the stored format itself; the upload-time override must keep out of it
        using var suppression = PictureConversionSuppression.Begin();

        foreach (var picture in pictures)
        {
            if (result.Converted >= batchSize)
            {
                result.MoreRemaining = true;
                break;
            }

            if (!IsConvertibleMimeType(picture.MimeType) || IsExcluded(picture))
            {
                result.Skipped++;
                continue;
            }

            try
            {
                var originalFileName = await GetOriginalFileNameAsync(picture);
                var originalPath = _fileProvider.Combine(imagesPath, originalFileName);

                var sourceBytes = await _pictureService.LoadPictureBinaryAsync(picture);
                if (sourceBytes == null || sourceBytes.Length == 0)
                {
                    result.Skipped++;
                    continue;
                }

                using var bitmap = SKBitmap.Decode(sourceBytes);
                if (bitmap == null)
                {
                    result.Skipped++;
                    continue;
                }

                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Webp, GetQuality());
                if (data == null)
                {
                    result.Skipped++;
                    continue;
                }

                var webpBytes = data.ToArray();

                //rewriting a picture to a larger file would be a loss twice over - bigger and lossy
                if (_settings.SkipIfLarger && webpBytes.Length >= sourceBytes.Length)
                {
                    result.Skipped++;
                    continue;
                }

                //keep the pre-conversion file before anything is overwritten. WebP is lossy, so
                //without this the original bytes are unrecoverable.
                if (_settings.KeepOriginals && _fileProvider.FileExists(originalPath))
                {
                    _fileProvider.CreateDirectory(backupPath);

                    var backupFilePath = _fileProvider.Combine(backupPath, originalFileName);

                    //an existing backup belongs to an earlier conversion of the same picture and is
                    //closer to the true original, so it is never overwritten
                    if (!_fileProvider.FileExists(backupFilePath))
                        _fileProvider.FileMove(originalPath, backupFilePath);
                }

                //core writes the new "{id}_0.webp", updates Picture.MimeType and, because isNew is
                //true, deletes the stale thumbs the next time the picture is requested. Changing
                //MimeType is what changes the generated file name - the name itself is derived, not
                //stored.
                await _pictureService.UpdatePictureAsync(picture.Id,
                    webpBytes,
                    MimeTypes.ImageWebp,
                    picture.SeoFilename,
                    picture.AltAttribute,
                    picture.TitleAttribute,
                    isNew: true,
                    validateBinary: false);

                //the copies made by the delivery half of this plugin were built from the old thumbs
                _webpImageService.ClearCacheForPicture(picture.Id);

                //the pre-conversion file is still on disk under its old extension when backups are
                //off; nothing else will ever read it
                if (!_settings.KeepOriginals && _fileProvider.FileExists(originalPath))
                    _fileProvider.DeleteFile(originalPath);

                result.Converted++;
                result.BytesSaved += sourceBytes.Length - webpBytes.Length;
            }
            catch (Exception exception)
            {
                result.Failed++;
                await _logger.ErrorAsync($"Image optimizer: could not convert picture {picture.Id} to WebP.", exception);
            }
        }

        return result;
    }

    public virtual async Task<PictureConversionResult> RestoreAsync(int batchSize)
    {
        var result = new PictureConversionResult();

        var backupPath = GetBackupPath();
        if (!_fileProvider.DirectoryExists(backupPath))
            return result;

        var imagesPath = GetImagesPath();

        //without this the override would re-encode every restored PNG straight back to WebP and the
        //restore would silently do nothing
        using var suppression = PictureConversionSuppression.Begin();

        foreach (var backupFilePath in _fileProvider.GetFiles(backupPath))
        {
            if (result.Converted >= batchSize)
            {
                result.MoreRemaining = true;
                break;
            }

            var fileName = Path.GetFileName(backupFilePath);

            try
            {
                //"0001374_0.png" -> picture 1374, original mime type image/png
                var idPart = fileName.Split('_')[0];
                if (!int.TryParse(idPart, out var pictureId) || pictureId <= 0)
                {
                    result.Skipped++;
                    continue;
                }

                var picture = await _pictureService.GetPictureByIdAsync(pictureId);
                if (picture == null)
                {
                    result.Skipped++;
                    continue;
                }

                var extension = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
                var mimeType = ImageOptimizerDefaults.GetMimeTypeFromExtension(extension);
                if (mimeType == null)
                {
                    result.Skipped++;
                    continue;
                }

                var originalBytes = await _fileProvider.ReadAllBytesAsync(backupFilePath);

                //this writes "{id}_0.{oldExtension}" back and puts the old MimeType in the row, which
                //is what restores the generated thumb names too
                await _pictureService.UpdatePictureAsync(picture.Id,
                    originalBytes,
                    mimeType,
                    picture.SeoFilename,
                    picture.AltAttribute,
                    picture.TitleAttribute,
                    isNew: true,
                    validateBinary: false);

                _webpImageService.ClearCacheForPicture(picture.Id);

                //the WebP written by the conversion is now orphaned
                var webpPath = _fileProvider.Combine(imagesPath, $"{picture.Id:0000000}_0.webp");
                if (_fileProvider.FileExists(webpPath))
                    _fileProvider.DeleteFile(webpPath);

                _fileProvider.DeleteFile(backupFilePath);

                result.Converted++;
            }
            catch (Exception exception)
            {
                result.Failed++;
                await _logger.ErrorAsync($"Image optimizer: could not restore '{fileName}'.", exception);
            }
        }

        return result;
    }

    public virtual async Task<(int total, int alreadyWebp, int convertible)> GetStatisticsAsync()
    {
        var pictures = await _pictureService.GetPicturesAsync();

        var total = pictures.Count;
        var alreadyWebp = pictures.Count(picture =>
            string.Equals(picture.MimeType, MimeTypes.ImageWebp, StringComparison.OrdinalIgnoreCase));
        var convertible = pictures.Count(picture => IsConvertibleMimeType(picture.MimeType) && !IsExcluded(picture));

        return (total, alreadyWebp, convertible);
    }

    #endregion
}
