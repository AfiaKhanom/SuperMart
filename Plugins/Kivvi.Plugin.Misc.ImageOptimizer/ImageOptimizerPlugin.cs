using System.Collections.Generic;
using System.Threading.Tasks;
using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Nop.Core;
using Nop.Core.Configuration;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;

namespace Kivvi.Plugin.Misc.ImageOptimizer;

public class ImageOptimizerPlugin : BasePlugin, IMiscPlugin
{
    #region Fields

    private readonly AppSettings _appSettings;
    private readonly ILocalizationService _localizationService;
    private readonly IPermissionService _permissionService;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly IWebpImageService _webpImageService;

    #endregion

    #region Ctor

    public ImageOptimizerPlugin(AppSettings appSettings,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IWebHelper webHelper,
        IWebpImageService webpImageService)
    {
        _appSettings = appSettings;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _webHelper = webHelper;
        _webpImageService = webpImageService;
    }

    #endregion

    #region Methods

    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/ImageOptimizer/Configure";
    }

    public override async Task InstallAsync()
    {
        //this plugin reads thumbs from, and writes its cache to, the local file system. With Azure
        //blob storage enabled nopCommerce swaps in AzurePictureService and the thumbs are not local,
        //so every lookup would miss. The <img> fallback would hide that completely and the plugin
        //would sit there doing nothing, which is worse than refusing to install.
        if (_appSettings.Get<AzureBlobConfig>().Enabled)
            throw new NopException("Kivvi Image Optimizer cannot be installed while Azure blob storage is enabled - it needs thumbnails on the local file system.");

        await _settingService.SaveSettingAsync(new ImageOptimizerSettings
        {
            //off until deliberately switched on, so installing changes nothing about the storefront
            Enabled = false,
            Quality = 80,
            //the store logo: 1442x800, 314 KB, flat colour and text - the worst case for lossy WebP
            //and better fixed by uploading a correctly sized file
            ExcludedPictureIds = "1324",
            ExcludedFilePatterns = string.Empty,
            SkipIfLarger = true,
            PreGenerateBatchSize = 100,
            //converting a source picture is lossy and cannot be undone without this
            KeepOriginals = true,
            //changes what is stored, not just what is served - stays off until asked for
            ConvertOnUpload = false
        });

        await _permissionService.InstallPermissionsAsync(new ImageOptimizerPermissionProvider());

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.Enabled"] = "Enabled",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.Enabled.Hint"] = "Serve WebP copies to browsers that support them. Originals are never modified, and browsers without WebP support keep receiving the original file.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.Quality"] = "Quality",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.Quality.Hint"] = "WebP encoder quality from 1 to 100. 80 matches what nopCommerce uses when it resizes images.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.ExcludedPictureIds"] = "Excluded picture IDs",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.ExcludedPictureIds.Hint"] = "Comma separated picture IDs that are never converted. Useful for logos and any image with text, where lossy compression is most visible.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.ExcludedFilePatterns"] = "Excluded file name patterns",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.ExcludedFilePatterns.Hint"] = "Comma separated text fragments. Any thumbnail whose file name contains one of them is never converted.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.SkipIfLarger"] = "Skip when WebP is larger",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.SkipIfLarger.Hint"] = "Discard a WebP copy that is not smaller than its source, so the original is served instead.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.PreGenerateBatchSize"] = "Pre-generate batch size",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.PreGenerateBatchSize.Hint"] = "How many images each pre-generate run converts, so a large catalogue is not done in one request.",

            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.ConvertOnUpload"] = "Convert new uploads",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.ConvertOnUpload.Hint"] = "Store newly uploaded pictures as WebP. This changes what is stored, not just what is served - a browser without WebP support has nothing to fall back to for a converted picture.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.KeepOriginals"] = "Keep pre-conversion originals",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Fields.KeepOriginals.Hint"] = "Move each replaced file to images/webp-originals instead of losing it. WebP is lossy, so this is the only thing that makes a conversion run reversible. Leave it on.",

            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources"] = "Convert stored pictures to WebP",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources.Result"] = "Converted {0}, skipped {1}, failed {2}. Saved {3:N0} KB.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources.MoreRemaining"] = "The batch filled up. Run it again to continue.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.ConvertSources.Warning"] = "This replaces the stored image and changes its MIME type in the database. Converted pictures have no non-WebP version left to fall back on.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.RestoreSources"] = "Restore original pictures",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.RestoreSources.Result"] = "Restored {0}, failed {1}.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.PictureStatistics"] = "Stored pictures: {0} total, {1} already WebP, {2} convertible",

            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.PreGenerate"] = "Pre-generate WebP copies",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.ClearCache"] = "Clear WebP cache",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.CacheStatistics"] = "Cached copies: {0} files, {1:N0} KB",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.PreGenerate.Result"] = "Converted {0}, skipped {1}, failed {2}. Saved {3:N0} KB.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.ClearCache.Result"] = "Deleted {0} cached copies.",
            [$"{ImageOptimizerDefaults.LocaleResourcePrefix}.Saved"] = "The settings have been saved."
        });

        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        //the cache is the only thing this plugin ever created on disk
        _webpImageService.ClearCache();

        await _settingService.DeleteSettingAsync<ImageOptimizerSettings>();

        await _permissionService.UninstallPermissionsAsync(new ImageOptimizerPermissionProvider());

        await _localizationService.DeleteLocaleResourcesAsync(ImageOptimizerDefaults.LocaleResourcePrefix);

        await base.UninstallAsync();
    }

    #endregion
}
