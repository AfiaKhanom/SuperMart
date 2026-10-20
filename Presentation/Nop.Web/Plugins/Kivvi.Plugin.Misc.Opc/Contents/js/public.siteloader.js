/*
** Kivvi site-wide loading indicator
**
** One state machine, two indicators:
**   bar     - background jQuery ajax and link navigation. Never blocks input.
**   overlay - place order, cart changes and form submits. Blocks input.
**
** Configuration arrives from the head as window.kivviLoaderSettings.
**
** jQuery is captured on DOM ready, never at load time. The script is registered from a
** PageRenderingEvent consumer, which runs before the layout appends nopCommerce's own scripts, so
** this file lands FIRST in the footer - ahead of jquery.min.js. Reading window.jQuery at load time
** gets undefined and the whole indicator silently does nothing. By DOMContentLoaded every
** parser-blocking script in the footer has executed and jQuery is there.
*/

(function () {
    'use strict';

    var $;

    var settings = window.kivviLoaderSettings || {};

    var SHOW_DELAY = settings.showDelayMs || 250;
    var MIN_VISIBLE = settings.minVisibleMs || 400;
    var SAFETY_TIMEOUT = settings.safetyTimeoutMs || 30000;

    // a click on Place Order that never reaches the server - the terms-of-service dialog, say -
    // must not leave the overlay up until the safety timeout
    var CONFIRM_ORDER_WATCHDOG = 1500;

    var ignoredFragments = settings.ignoredUrlFragments || [];
    var blockingFragments = settings.blockingUrlFragments || [];
    var confirmOrderFragment = (settings.confirmOrderUrlFragment || 'opc/confirmorder').toLowerCase();
    var messages = settings.messages || {};

    var $bar, $overlay, $message;
    var pendingMessage = '';
    var confirmOrderPending = false;
    var confirmOrderWatchdog = null;

    /*
    ** Reference-counted indicator with a show delay, a minimum visible time and a safety timeout.
    ** Nothing renders for requests that finish inside the delay, and nothing can stay on screen
    ** forever when a request never answers.
    */
    function createIndicator(onShow, onHide) {
        var count = 0;
        var visible = false;
        var shownAt = 0;
        var showTimer = null;
        var hideTimer = null;
        var safetyTimer = null;

        function clearTimers() {
            if (showTimer) {
                clearTimeout(showTimer);
                showTimer = null;
            }
            if (hideTimer) {
                clearTimeout(hideTimer);
                hideTimer = null;
            }
            if (safetyTimer) {
                clearTimeout(safetyTimer);
                safetyTimer = null;
            }
        }

        function show() {
            showTimer = null;
            visible = true;
            shownAt = new Date().getTime();
            onShow();

            safetyTimer = setTimeout(function () {
                reset();
            }, SAFETY_TIMEOUT);
        }

        function hideNow() {
            clearTimers();
            visible = false;
            shownAt = 0;
            onHide();
        }

        function begin() {
            count++;

            if (count === 1 && !visible && !showTimer) {
                showTimer = setTimeout(show, SHOW_DELAY);
            }
        }

        function end() {
            count = Math.max(0, count - 1);

            if (count > 0) {
                return;
            }

            // finished inside the show delay - nothing was ever rendered
            if (showTimer) {
                clearTimeout(showTimer);
                showTimer = null;
                return;
            }

            if (!visible) {
                return;
            }

            var remaining = Math.max(0, MIN_VISIBLE - (new Date().getTime() - shownAt));

            if (hideTimer) {
                clearTimeout(hideTimer);
            }

            hideTimer = setTimeout(function () {
                hideTimer = null;
                if (count === 0) {
                    hideNow();
                }
            }, remaining);
        }

        function reset() {
            count = 0;
            hideNow();
        }

        return {
            begin: begin,
            end: end,
            reset: reset
        };
    }

    var bar = createIndicator(
        function () {
            $bar.addClass('kivvi-loader-active');
        },
        function () {
            $bar.removeClass('kivvi-loader-active');
        });

    var overlay = createIndicator(
        function () {
            $message.text(pendingMessage || messages.pleaseWait || '');
            $overlay.addClass('kivvi-loader-active');
            $bar.addClass('kivvi-loader-suppressed');
            $('body').addClass('kivvi-loader-blocked').attr('aria-busy', 'true');
        },
        function () {
            $overlay.removeClass('kivvi-loader-active');
            $bar.removeClass('kivvi-loader-suppressed');
            $('body').removeClass('kivvi-loader-blocked').removeAttr('aria-busy');
            pendingMessage = '';
        });

    function blockWith(message) {
        pendingMessage = message || messages.pleaseWait || '';
        overlay.begin();
    }

    function matchesAny(url, fragments) {
        for (var i = 0; i < fragments.length; i++) {
            if (fragments[i] && url.indexOf(fragments[i].toLowerCase()) >= 0) {
                return true;
            }
        }
        return false;
    }

    function optedOut($el) {
        return $el.is('[data-no-loader]') || $el.closest('[data-no-loader]').length > 0;
    }

    function clearConfirmOrderWatchdog() {
        if (confirmOrderWatchdog) {
            clearTimeout(confirmOrderWatchdog);
            confirmOrderWatchdog = null;
        }
    }

    function endConfirmOrder() {
        if (!confirmOrderPending) {
            return;
        }
        confirmOrderPending = false;
        clearConfirmOrderWatchdog();
        overlay.end();
    }

    /* ajax - covers every $.ajax call on the store, core and plugin alike */

    function onAjaxSend(event, xhr, options) {
        var url = (options.url || '').toLowerCase();

        if (matchesAny(url, ignoredFragments)) {
            xhr.kivviIndicator = 'none';
            return;
        }

        if (url.indexOf(confirmOrderFragment) >= 0) {
            xhr.kivviIndicator = 'confirm-order';

            // the click handler normally opens the overlay before the forms are serialized; this
            // covers a confirm posted from anywhere else
            if (!confirmOrderPending) {
                confirmOrderPending = true;
                blockWith(messages.placingOrder);
            }
            clearConfirmOrderWatchdog();
            return;
        }

        if (matchesAny(url, blockingFragments)) {
            xhr.kivviIndicator = 'overlay';
            blockWith(messages.updatingCart);
            return;
        }

        xhr.kivviIndicator = 'bar';
        bar.begin();
    }

    function onAjaxComplete(event, xhr) {
        switch (xhr.kivviIndicator) {
            case 'confirm-order':
                // a successful confirm answers with a redirect url and the browser is about to
                // leave, so the overlay stays up until the next page paints. Anything else - a
                // validation error, a failed request - hands the checkout back to the customer.
                var response = xhr.responseJSON;
                if (!response || !response.RedirectUrl) {
                    endConfirmOrder();
                }
                break;
            case 'overlay':
                overlay.end();
                break;
            case 'bar':
                bar.end();
                break;
        }
    }

    /* blocking triggers */

    function bindPlaceOrder() {
        $(document).on('click', '#confirm-order-button', function (event) {
            if (event.isDefaultPrevented() || $(this).prop('disabled') || confirmOrderPending) {
                return;
            }

            confirmOrderPending = true;
            blockWith(messages.placingOrder);

            // released again if no confirm request follows the click
            clearConfirmOrderWatchdog();
            confirmOrderWatchdog = setTimeout(function () {
                confirmOrderWatchdog = null;
                endConfirmOrder();
            }, CONFIRM_ORDER_WATCHDOG);
        });
    }

    function bindFormSubmit() {
        $(document).on('submit', 'form', function (event) {
            // this handler is delegated to the document, so it runs after the handlers bound to the
            // form itself - an ajax form that cancelled the submit is already marked here
            if (event.isDefaultPrevented()) {
                return;
            }

            var $form = $(this);

            if (optedOut($form)) {
                return;
            }

            var target = $form.attr('target');
            if (target && target !== '_self') {
                return;
            }

            blockWith($form.hasClass('kivvi-flyout-cart-remove-form')
                ? messages.updatingCart
                : messages.loading);
        });
    }

    /*
    ** Link navigation gets the bar, never the overlay. Dimming and blocking the page on every
    ** category and product click made the whole store feel slow: the waits were always there, the
    ** overlay just put them on screen and took the page away while they ran. The bar says "working"
    ** without stopping anyone.
    */
    function bindLinkNavigation() {
        $(document).on('click', 'a', function (event) {
            if (event.isDefaultPrevented()) {
                return;
            }

            // middle click and modified clicks open elsewhere, this page is not going anywhere
            if (event.which > 1 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
                return;
            }

            var $link = $(this);

            if (optedOut($link) || $link.is('[download]')) {
                return;
            }

            var target = $link.attr('target');
            if (target && target !== '_self') {
                return;
            }

            var href = ($link.attr('href') || '').trim();
            if (!href) {
                return;
            }

            var lower = href.toLowerCase();
            if (lower.charAt(0) === '#'
                || lower.indexOf('javascript:') === 0
                || lower.indexOf('mailto:') === 0
                || lower.indexOf('tel:') === 0) {
                return;
            }

            // no end() - the page is leaving and the bar leaves with it. A navigation the customer
            // cancels is cleared by the safety timeout, and the bar blocks nothing meanwhile.
            bar.begin();
        });
    }

    function bindPageShow() {
        /*
        ** There is deliberately no beforeunload handler. Registering one disables the back-forward
        ** cache in Firefox and Safari, which turns an instant Back into a full reload - a real
        ** slowdown, traded for an indicator on script-driven navigation the click and submit hooks
        ** cannot see. Not worth it.
        **
        ** A page restored from the back-forward cache keeps the DOM it was unloaded with, bar and
        ** overlay included, so every indicator is reset on the way back in.
        */
        $(window).on('pageshow', function () {
            confirmOrderPending = false;
            clearConfirmOrderWatchdog();
            overlay.reset();
            bar.reset();
        });
    }

    /*
    ** The markup is built here rather than rendered by a view: the indicator is wired up from a
    ** PageRenderingEvent consumer, which can append head and script parts but cannot emit body
    ** markup. The spinner is a CSS ring, so there is no image to wait for.
    */
    function buildDom() {
        var bar = document.createElement('div');
        bar.id = 'kivvi-loader-bar';
        bar.setAttribute('aria-hidden', 'true');

        var overlay = document.createElement('div');
        overlay.id = 'kivvi-loader-overlay';
        overlay.setAttribute('role', 'status');
        overlay.setAttribute('aria-live', 'polite');

        var box = document.createElement('div');
        box.className = 'kivvi-loader-box';

        var spinner = document.createElement('span');
        spinner.className = 'kivvi-loader-spinner';
        spinner.setAttribute('aria-hidden', 'true');

        var message = document.createElement('span');
        message.className = 'kivvi-loader-message';

        box.appendChild(spinner);
        box.appendChild(message);
        overlay.appendChild(box);

        document.body.appendChild(bar);
        document.body.appendChild(overlay);
    }

    function init() {
        $ = window.jQuery;

        if (!$) {
            return;
        }

        buildDom();

        $bar = $('#kivvi-loader-bar');
        $overlay = $('#kivvi-loader-overlay');
        $message = $overlay.find('.kivvi-loader-message');

        if (!$bar.length || !$overlay.length) {
            return;
        }

        $(document).ajaxSend(onAjaxSend);
        $(document).ajaxComplete(onAjaxComplete);

        bindPlaceOrder();
        bindFormSubmit();
        bindLinkNavigation();
        bindPageShow();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
