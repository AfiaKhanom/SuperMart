/*
** Voyage storefront behaviour (all public pages, Voyage theme only)
**
** Loaded by Infrastructure/PublicStylesEventConsumer.cs when the working theme is Voyage.
*/
(function ($) {
    'use strict';

    if (typeof $ === 'undefined') {
        return;
    }

    // Product page gallery: hovering a thumbnail shows it as the main picture.
    //
    // Works with either gallery the product page can render - hovering performs the click the
    // gallery already handles, so the gallery's own swap logic (lightbox link, zoom image, active
    // state) stays in charge and no plugin is required:
    //   - Voyage's own gallery (Themes/Voyage/Views/Product/_ProductDetailsPictures.cshtml,
    //     "standard gallery" layout): .picture-thumbs .thumb-item img[data-defaultsize]
    //   - SevenSpikes Cloud Zoom, when that plugin is active: .picture-thumbs a.cloudzoom-gallery
    // The "extended gallery" layout shows every picture at full size, so it has nothing to swap.
    //
    // Only on devices that can hover: on touch screens a tap already swaps the picture.
    var canHover = window.matchMedia && window.matchMedia('(hover: hover) and (pointer: fine)').matches;
    if (!canHover) {
        return;
    }

    var VOYAGE_THUMB = '.picture-thumbs .thumb-item img[data-defaultsize]';
    var CLOUDZOOM_THUMB = '.picture-thumbs a.cloudzoom-gallery';
    var hoverTimer = null;

    function isShowing(thumb) {
        var $thumb = $(thumb);

        if ($thumb.is(CLOUDZOOM_THUMB)) {
            return $thumb.hasClass('cloudzoom-gallery-active');
        }

        var $main = $thumb.closest('.picture-gallery').find('.picture img').first();
        return $main.length > 0 && $main.attr('src') === $thumb.attr('data-defaultsize');
    }

    $(document).on('mouseenter', VOYAGE_THUMB + ', ' + CLOUDZOOM_THUMB, function () {
        var thumb = this;
        clearTimeout(hoverTimer);
        // a short delay so sweeping the cursor across the row does not flicker through every image
        hoverTimer = setTimeout(function () {
            if (!isShowing(thumb)) {
                $(thumb).trigger('click');
            }
        }, 120);
    });

    $(document).on('mouseleave', VOYAGE_THUMB + ', ' + CLOUDZOOM_THUMB, function () {
        clearTimeout(hoverTimer);
    });
})(window.jQuery);
