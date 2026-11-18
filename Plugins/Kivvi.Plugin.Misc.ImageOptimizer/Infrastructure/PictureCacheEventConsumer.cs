using System.Threading.Tasks;
using Kivvi.Plugin.Misc.ImageOptimizer.Services;
using Nop.Core.Domain.Media;
using Nop.Core.Events;
using Nop.Services.Events;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Infrastructure;

/// <summary>
/// Keeps the WebP cache in step with the pictures it was made from.
///
/// nopCommerce deletes its own thumbs when a picture changes (PictureService.DeletePictureThumbsAsync)
/// but knows nothing about this plugin's copies. Without this consumer, replacing a product photo
/// would leave the previous WebP being served for a year - the cache headers say max-age=31536000 and
/// the file name does not change when the image behind it does.
///
/// Auto-registered by assembly scanning; no DI entry needed.
/// </summary>
public class PictureCacheEventConsumer :
    IConsumer<EntityUpdatedEvent<Picture>>,
    IConsumer<EntityDeletedEvent<Picture>>
{
    #region Fields

    private readonly IWebpImageService _webpImageService;

    #endregion

    #region Ctor

    public PictureCacheEventConsumer(IWebpImageService webpImageService)
    {
        _webpImageService = webpImageService;
    }

    #endregion

    #region Methods

    public Task HandleEventAsync(EntityUpdatedEvent<Picture> eventMessage)
    {
        _webpImageService.ClearCacheForPicture(eventMessage.Entity?.Id ?? 0);

        return Task.CompletedTask;
    }

    public Task HandleEventAsync(EntityDeletedEvent<Picture> eventMessage)
    {
        _webpImageService.ClearCacheForPicture(eventMessage.Entity?.Id ?? 0);

        return Task.CompletedTask;
    }

    #endregion
}
