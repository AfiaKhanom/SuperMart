using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nop.Core;
using Nop.Core.Domain.Media;
using Nop.Core.Infrastructure;
using Nop.Services.Logging;
using SkiaSharp;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Services;

/// <summary>
/// Makes and manages WebP copies of nopCommerce's own thumbnails.
///
/// Nothing here writes to or deletes anything outside <see cref="ImageOptimizerDefaults.WebpCacheDirectory"/>.
/// The thumbs directory is opened read-only, and the original uploads under wwwroot/images are never
/// touched at all - which is what makes this feature reversible by unticking a checkbox.
/// </summary>
public class WebpImageService : IWebpImageService
{
    #region Fields

    private readonly ILogger _logger;
    private readonly INopFileProvider _fileProvider;
    private readonly ImageOptimizerSettings _settings;
    private readonly MediaSettings _mediaSettings;

    #endregion

    #region Ctor

    public WebpImageService(ILogger logger,
        INopFileProvider fileProvider,
        ImageOptimizerSettings settings,
        MediaSettings mediaSettings)
    {
        _logger = logger;
        _fileProvider = fileProvider;
        _settings = settings;
        _mediaSettings = mediaSettings;
    }

    #endregion

    #region Utilities

    protected virtual string GetThumbsPath()
    {
        return _fileProvider.GetAbsolutePath(ImageOptimizerDefaults.ThumbsDirectory);
    }

    protected virtual string GetCachePath()
    {
        return _fileProvider.GetAbsolutePath(ImageOptimizerDefaults.WebpCacheDirectory);
    }

    /// <summary>
    /// Reject anything that is not a plain file name.
    ///
    /// This is the security boundary of the whole plugin: the name arrives from the url and is used
    /// to open a file. Directory separators, "..", rooted paths and any name the framework does not
    /// consider a bare file name are refused outright rather than normalised, because normalising is
    /// where path traversal bugs come from.
    /// </summary>
    protected virtual bool IsSafeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        if (fileName.Contains("..", StringComparison.Ordinal))
            return false;

        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return false;

        if (fileName.Contains('/') || fileName.Contains('\\'))
            return false;

        //Path.GetFileName is a no-op for a name that is already bare; anything else is a rejection
        return string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal);
    }

    /// <summary>
    /// "0001374_busy-book_440.png.webp" -> "0001374_busy-book_440.png"
    /// </summary>
    protected virtual string GetSourceFileName(string webpFileName)
    {
        if (!webpFileName.EndsWith(ImageOptimizerDefaults.WebpExtension, StringComparison.OrdinalIgnoreCase))
            return null;

        var sourceFileName = webpFileName[..^ImageOptimizerDefaults.WebpExtension.Length];

        return string.IsNullOrEmpty(sourceFileName) ? null : sourceFileName;
    }

    /// <summary>
    /// nopCommerce names every thumb "{pictureId:0000000}_..." (PictureService.GetPictureUrlAsync),
    /// so the leading digits identify the picture. Used both for the exclusion list and to purge one
    /// picture's copies when its image changes.
    /// </summary>
    protected virtual int GetPictureId(string fileName)
    {
        var digits = new string(fileName.TakeWhile(char.IsDigit).ToArray());

        return int.TryParse(digits, out var pictureId) ? pictureId : 0;
    }

    protected virtual bool IsExcluded(string sourceFileName)
    {
        if (!string.IsNullOrWhiteSpace(_settings.ExcludedPictureIds))
        {
            var pictureId = GetPictureId(sourceFileName);
            if (pictureId > 0)
            {
                var excludedIds = _settings.ExcludedPictureIds
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(value => int.TryParse(value, out var id) ? id : 0)
                    .Where(id => id > 0);

                if (excludedIds.Contains(pictureId))
                    return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(_settings.ExcludedFilePatterns))
        {
            var patterns = _settings.ExcludedFilePatterns
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (patterns.Any(pattern => sourceFileName.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
                return true;
        }

        return false;
    }

    protected virtual bool IsConvertible(string sourceFileName)
    {
        var extension = Path.GetExtension(sourceFileName);

        return ImageOptimizerDefaults.ConvertibleExtensions
            .Contains(extension, StringComparer.OrdinalIgnoreCase);
    }

    protected virtual int GetQuality()
    {
        if (_settings.Quality is > 0 and <= 100)
            return _settings.Quality;

        return _mediaSettings.DefaultImageQuality > 0 ? _mediaSettings.DefaultImageQuality : 80;
    }

    /// <summary>
    /// Encode one file. Returns the bytes written, or -1 when the copy was not worth keeping.
    /// </summary>
    protected virtual async Task<long> ConvertAsync(string sourcePath, string targetPath)
    {
        var sourceBytes = await _fileProvider.ReadAllBytesAsync(sourcePath);
        if (sourceBytes == null || sourceBytes.Length == 0)
            return -1;

        using var bitmap = SKBitmap.Decode(sourceBytes);
        if (bitmap == null)
            return -1;

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Webp, GetQuality());
        if (data == null)
            return -1;

        var webpBytes = data.ToArray();

        //a copy that is not smaller costs an extra request and saves nothing
        if (_settings.SkipIfLarger && webpBytes.Length >= sourceBytes.Length)
            return -1;

        _fileProvider.CreateDirectory(GetCachePath());

        //the named mutex mirrors what core does in PictureService.GetPictureUrlAsync: two requests
        //for the same missing image arrive together often enough to matter, and the lock is per file
        //so it costs nothing for every other image
        using var mutex = new Mutex(false, $"kivvi-webp-{Path.GetFileName(targetPath)}");
        mutex.WaitOne();
        try
        {
            //another thread may have finished while this one waited
            if (_fileProvider.FileExists(targetPath))
                return new FileInfo(targetPath).Length;

            await _fileProvider.WriteAllBytesAsync(targetPath, webpBytes);
        }
        finally
        {
            mutex.ReleaseMutex();
        }

        return webpBytes.Length;
    }

    #endregion

    #region Methods

    public virtual string GetWebpUrl(string thumbUrl)
    {
        if (!_settings.Enabled || string.IsNullOrWhiteSpace(thumbUrl))
            return null;

        //a data: uri placeholder, an absolute url to another host, or anything that is not a thumb
        if (!thumbUrl.Contains("/images/thumbs/", StringComparison.OrdinalIgnoreCase))
            return null;

        //drop any query string before reading the file name
        var path = thumbUrl.Split('?')[0];
        var fileName = path[(path.LastIndexOf('/') + 1)..];

        if (!IsSafeFileName(fileName) || !IsConvertible(fileName) || IsExcluded(fileName))
            return null;

        return $"{ImageOptimizerDefaults.WebpRequestPath}/{fileName}{ImageOptimizerDefaults.WebpExtension}";
    }

    public virtual async Task<string> EnsureWebpFileAsync(string webpFileName)
    {
        if (!_settings.Enabled || !IsSafeFileName(webpFileName))
            return null;

        var sourceFileName = GetSourceFileName(webpFileName);
        if (sourceFileName == null || !IsConvertible(sourceFileName) || IsExcluded(sourceFileName))
            return null;

        var targetPath = _fileProvider.Combine(GetCachePath(), webpFileName);
        if (_fileProvider.FileExists(targetPath))
            return targetPath;

        var sourcePath = _fileProvider.Combine(GetThumbsPath(), sourceFileName);
        if (!_fileProvider.FileExists(sourcePath))
            return null;

        try
        {
            var written = await ConvertAsync(sourcePath, targetPath);

            return written < 0 ? null : targetPath;
        }
        catch (Exception exception)
        {
            //a failure here is not an error page - the <img> fallback already covers the customer,
            //so log it and let the caller answer 404
            await _logger.ErrorAsync($"Image optimizer: could not create WebP copy of '{sourceFileName}'.", exception);

            return null;
        }
    }

    public virtual async Task<(int converted, int skipped, int failed, long bytesSaved)> PreGenerateAsync(int batchSize)
    {
        var converted = 0;
        var skipped = 0;
        var failed = 0;
        long bytesSaved = 0;

        var thumbsPath = GetThumbsPath();
        if (!_fileProvider.DirectoryExists(thumbsPath))
            return (converted, skipped, failed, bytesSaved);

        var cachePath = GetCachePath();
        _fileProvider.CreateDirectory(cachePath);

        var sourceFiles = _fileProvider.GetFiles(thumbsPath)
            .Select(Path.GetFileName)
            .Where(fileName => IsSafeFileName(fileName) && IsConvertible(fileName) && !IsExcluded(fileName))
            .ToList();

        foreach (var sourceFileName in sourceFiles)
        {
            if (converted >= batchSize)
                break;

            var webpFileName = $"{sourceFileName}{ImageOptimizerDefaults.WebpExtension}";
            var targetPath = _fileProvider.Combine(cachePath, webpFileName);

            if (_fileProvider.FileExists(targetPath))
            {
                skipped++;
                continue;
            }

            var sourcePath = _fileProvider.Combine(thumbsPath, sourceFileName);

            try
            {
                var sourceLength = new FileInfo(sourcePath).Length;
                var written = await ConvertAsync(sourcePath, targetPath);

                if (written < 0)
                {
                    skipped++;
                    continue;
                }

                converted++;
                bytesSaved += sourceLength - written;
            }
            catch (Exception exception)
            {
                failed++;
                await _logger.ErrorAsync($"Image optimizer: could not create WebP copy of '{sourceFileName}'.", exception);
            }
        }

        return (converted, skipped, failed, bytesSaved);
    }

    public virtual int ClearCache()
    {
        var cachePath = GetCachePath();
        if (!_fileProvider.DirectoryExists(cachePath))
            return 0;

        var deleted = 0;

        foreach (var filePath in _fileProvider.GetFiles(cachePath, $"*{ImageOptimizerDefaults.WebpExtension}"))
        {
            _fileProvider.DeleteFile(filePath);
            deleted++;
        }

        return deleted;
    }

    public virtual int ClearCacheForPicture(int pictureId)
    {
        var cachePath = GetCachePath();
        if (pictureId <= 0 || !_fileProvider.DirectoryExists(cachePath))
            return 0;

        var deleted = 0;

        //thumbs are named "{pictureId:0000000}_..." or "{pictureId:0000000}.", so the id plus its
        //separator is enough to match every size of one picture without matching its neighbours
        var prefix = $"{pictureId:0000000}";

        foreach (var filePath in _fileProvider.GetFiles(cachePath, $"{prefix}*{ImageOptimizerDefaults.WebpExtension}"))
        {
            var fileName = Path.GetFileName(filePath);

            //"0000123" must not match "00001234"
            if (fileName.Length > prefix.Length && fileName[prefix.Length] is not ('_' or '.'))
                continue;

            _fileProvider.DeleteFile(filePath);
            deleted++;
        }

        return deleted;
    }

    public virtual (int fileCount, long bytes) GetCacheStatistics()
    {
        var cachePath = GetCachePath();
        if (!_fileProvider.DirectoryExists(cachePath))
            return (0, 0);

        var files = _fileProvider.GetFiles(cachePath, $"*{ImageOptimizerDefaults.WebpExtension}");

        return (files.Length, files.Sum(filePath => new FileInfo(filePath).Length));
    }

    #endregion
}
