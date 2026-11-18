using System.Threading.Tasks;
using Kivvi.Plugin.Misc.ImageOptimizer.Areas.Admin.Models;
using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class ImageOptimizerController : BasePluginController
{
    #region Fields

    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly IPermissionService _permissionService;
    private readonly ISettingService _settingService;
    private readonly IPictureConversionService _pictureConversionService;
    private readonly IWebpImageService _webpImageService;
    private readonly ImageOptimizerSettings _settings;

    #endregion

    #region Ctor

    public ImageOptimizerController(ILocalizationService localizationService,
        INotificationService notificationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IPictureConversionService pictureConversionService,
        IWebpImageService webpImageService,
        ImageOptimizerSettings settings)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _pictureConversionService = pictureConversionService;
        _webpImageService = webpImageService;
        _settings = settings;
    }

    #endregion

    #region Utilities

    private async Task<ConfigurationModel> PrepareModelAsync()
    {
        var (fileCount, bytes) = _webpImageService.GetCacheStatistics();
        var (total, alreadyWebp, convertible) = await _pictureConversionService.GetStatisticsAsync();

        return new ConfigurationModel
        {
            Enabled = _settings.Enabled,
            Quality = _settings.Quality,
            ExcludedPictureIds = _settings.ExcludedPictureIds,
            ExcludedFilePatterns = _settings.ExcludedFilePatterns,
            SkipIfLarger = _settings.SkipIfLarger,
            PreGenerateBatchSize = _settings.PreGenerateBatchSize,
            ConvertOnUpload = _settings.ConvertOnUpload,
            KeepOriginals = _settings.KeepOriginals,
            CachedFileCount = fileCount,
            CachedBytes = bytes,
            TotalPictures = total,
            AlreadyWebpPictures = alreadyWebp,
            ConvertiblePictures = convertible
        };
    }

    #endregion

    #region Methods

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(ImageOptimizerPermissionProvider.ManageImageOptimizer))
            return AccessDeniedView();

        return View("~/Plugins/Kivvi.Plugin.Misc.ImageOptimizer/Areas/Admin/Views/ImageOptimizer/Configure.cshtml",
            await PrepareModelAsync());
    }

    [HttpPost, ActionName("Configure")]
    [FormValueRequired("save")]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!await _permissionService.AuthorizeAsync(ImageOptimizerPermissionProvider.ManageImageOptimizer))
            return AccessDeniedView();

        if (!ModelState.IsValid)
            return await Configure();

        _settings.Enabled = model.Enabled;
        _settings.Quality = model.Quality is > 0 and <= 100 ? model.Quality : 80;
        _settings.ExcludedPictureIds = model.ExcludedPictureIds;
        _settings.ExcludedFilePatterns = model.ExcludedFilePatterns;
        _settings.SkipIfLarger = model.SkipIfLarger;
        _settings.PreGenerateBatchSize = model.PreGenerateBatchSize > 0 ? model.PreGenerateBatchSize : 100;
        _settings.ConvertOnUpload = model.ConvertOnUpload;
        _settings.KeepOriginals = model.KeepOriginals;

        await _settingService.SaveSettingAsync(_settings);
        await _settingService.ClearCacheAsync();

        //quality and the exclusion lists are baked into the cached files, so anything already
        //generated would keep being served under the old settings for a year
        _webpImageService.ClearCache();

        _notificationService.SuccessNotification(
            await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.Saved"));

        return await Configure();
    }

    [HttpPost, ActionName("Configure")]
    [FormValueRequired("pre-generate")]
    public async Task<IActionResult> PreGenerate()
    {
        if (!await _permissionService.AuthorizeAsync(ImageOptimizerPermissionProvider.ManageImageOptimizer))
            return AccessDeniedView();

        var (converted, skipped, failed, bytesSaved) =
            await _webpImageService.PreGenerateAsync(_settings.PreGenerateBatchSize > 0 ? _settings.PreGenerateBatchSize : 100);

        var format = await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.PreGenerate.Result");
        _notificationService.SuccessNotification(string.Format(format, converted, skipped, failed, bytesSaved / 1024));

        return await Configure();
    }

    [HttpPost, ActionName("Configure")]
    [FormValueRequired("clear-cache")]
    public async Task<IActionResult> ClearCache()
    {
        if (!await _permissionService.AuthorizeAsync(ImageOptimizerPermissionProvider.ManageImageOptimizer))
            return AccessDeniedView();

        var deleted = _webpImageService.ClearCache();

        var format = await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.ClearCache.Result");
        _notificationService.SuccessNotification(string.Format(format, deleted));

        return await Configure();
    }

    /// <summary>
    /// Rewrites the stored pictures themselves - the file on disk is replaced and Picture.MimeType
    /// changes, so nopCommerce generates .webp thumbnails from then on. Unlike everything else on
    /// this page it is destructive; the pre-conversion files are kept when KeepOriginals is on.
    /// </summary>
    [HttpPost, ActionName("Configure")]
    [FormValueRequired("convert-sources")]
    public async Task<IActionResult> ConvertSources()
    {
        if (!await _permissionService.AuthorizeAsync(ImageOptimizerPermissionProvider.ManageImageOptimizer))
            return AccessDeniedView();

        var batchSize = _settings.PreGenerateBatchSize > 0 ? _settings.PreGenerateBatchSize : 100;
        var result = await _pictureConversionService.ConvertAsync(batchSize);

        var format = await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources.Result");
        _notificationService.SuccessNotification(
            string.Format(format, result.Converted, result.Skipped, result.Failed, result.BytesSaved / 1024));

        if (result.MoreRemaining)
        {
            _notificationService.WarningNotification(
                await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources.MoreRemaining"));
        }

        return await Configure();
    }

    [HttpPost, ActionName("Configure")]
    [FormValueRequired("restore-sources")]
    public async Task<IActionResult> RestoreSources()
    {
        if (!await _permissionService.AuthorizeAsync(ImageOptimizerPermissionProvider.ManageImageOptimizer))
            return AccessDeniedView();

        var batchSize = _settings.PreGenerateBatchSize > 0 ? _settings.PreGenerateBatchSize : 100;
        var result = await _pictureConversionService.RestoreAsync(batchSize);

        var format = await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.RestoreSources.Result");
        _notificationService.SuccessNotification(string.Format(format, result.Converted, result.Failed));

        if (result.MoreRemaining)
        {
            _notificationService.WarningNotification(
                await _localizationService.GetResourceAsync($"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources.MoreRemaining"));
        }

        return await Configure();
    }

    #endregion
}
