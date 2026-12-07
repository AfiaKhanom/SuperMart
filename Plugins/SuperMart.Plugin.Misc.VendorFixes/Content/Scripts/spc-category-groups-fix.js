/*
 * Workarounds for SevenSpikes Smart Product Collections admin bugs. No vendor file is changed.
 * See src/contexts/specs/spc-category-groups-save-fix-spec.md
 *
 * 1. Category list (Category Product Collections page only): the vendor serializer
 *    (SmartProductCollectionsCategoriesAdmin.min.js) skips server-rendered category chips and
 *    never writes the "," separator, so only one category survives a save. The
 *    categoryGroupIds parameter of SaveCategoryGroupIdsSetting and the hidden #CategoryGroupIds
 *    field are rebuilt before they are sent.
 *
 * 2. Tab Builder (Category Product Collections and Custom Product Collections edit pages):
 *    Kendo 2024 breaks the vendor's "Add New" tab (SmartProductCollectionsAdmin.min.js).
 *    See initAddNewTabFix.
 */
(function () {
    'use strict';

    function samePath(url, otherUrl) {
        if (!url || !otherUrl)
            return false;

        var a = document.createElement('a');
        a.href = url;
        var b = document.createElement('a');
        b.href = otherUrl;

        return a.pathname.toLowerCase() === b.pathname.toLowerCase();
    }

    function readInt(value) {
        return parseInt(value, 10) || 0;
    }

    // ids live on span.sortable (server-rendered chips) or on a child span (chips added in the
    // current session)
    function chipSource($, $chip) {
        return $chip.is('[data-categoryid]') ? $chip : $chip.children('[data-categoryid]').first();
    }

    function initCategoryListFix($) {
        var $wrapper = $('.category-autocomplete-wrapper');
        if ($wrapper.length === 0)
            return;

        var saveUrl = $wrapper.attr('data-savecategorygroupidssettingurl');
        if (!saveUrl)
            return;

        // Builds "categoryId:productGroupId,..." from every chip, in display order
        function buildCategoryGroupIds() {
            var pairs = [];

            $('.categories-sortable-list > span.sortable').each(function () {
                var $source = chipSource($, $(this));
                if ($source.length === 0)
                    return;

                var categoryId = readInt($source.attr('data-categoryid'));
                var groupId = readInt($source.attr('data-productgroupid'));

                // groupId 0 = group still being created; the vendor resends once it exists
                if (categoryId <= 0 || groupId <= 0)
                    return;

                pairs.push(categoryId + ':' + groupId);
            });

            return pairs.join(',');
        }

        $.ajaxPrefilter(function (options) {
            if (!samePath(options.url, saveUrl) || typeof options.data !== 'string')
                return;

            var value = buildCategoryGroupIds();
            $('#CategoryGroupIds').val(value);

            var params = new URLSearchParams(options.data);
            params.set('categoryGroupIds', value);
            options.data = params.toString();
        });

        $wrapper.closest('form').on('submit', function () {
            $('#CategoryGroupIds').val(buildCategoryGroupIds());
        });
    }

    /*
     * Tab Builder fix.
     * - Kendo 2024 rebuilds the tab <li> elements and drops id="add-new-item-from-tabstrip-button",
     *   so the vendor's id-bound "Add New" handler never attaches and no CreateGroupItem is sent.
     * - When the vendor does send CreateGroupItem (e.g. .add-new-group-item-button with no tabs),
     *   its success handler crashes while inserting the tab, so the tab is saved but not shown.
     * So: an "Add New" click that produced no vendor request sends CreateGroupItem itself, and
     * after every successful CreateGroupItem the Tab Builder is reloaded so the server renders it:
     * via the active chip's pencil on the category page, or a page reload on the custom
     * collection page. A working vendor handler wins: if it sent the request, nothing is resent.
     */
    function initAddNewTabFix($) {
        var addNewSelector = '#add-new-item-from-tabstrip-button, .visualized-tabs-wrapper .add-new-group-item-button';
        var createRequestsSent = 0;
        var createRequestsPending = 0;

        function createGroupItemUrl() {
            return $('.visualized-tabs-wrapper').attr('data-creategroupitemurl');
        }

        function activeChip() {
            return $('.categories-sortable-list > span.sortable.active');
        }

        // custom collection page: the group id is the page model's hidden #Id
        function pageGroupId() {
            return readInt($('#Id').val());
        }

        // the Add New tab is recognised by the panel it controls (the vendor's
        // .add-new-item-tabstrip-content) or by being the last tab in #tabstrip
        function isAddNewClick(target) {
            if (target.closest(addNewSelector))
                return true;

            var tabstrip = document.getElementById('tabstrip');
            if (!tabstrip || !tabstrip.contains(target))
                return false;

            var tab = target.closest('li, [role="tab"]');
            if (!tab || !tabstrip.contains(tab))
                return false;

            var panelId = tab.getAttribute('aria-controls');
            var panel = panelId ? document.getElementById(panelId) : null;
            if (panel && panel.classList.contains('add-new-item-tabstrip-content'))
                return true;

            // the vendor always keeps Add New as the last tab (new tabs are inserted before it)
            var tabs = tab.parentElement ? tab.parentElement.querySelectorAll(':scope > li, :scope > [role="tab"]') : [];
            return tabs.length > 0 && tabs[tabs.length - 1] === tab;
        }

        // copies child-span ids onto the chip, so the vendor's pencil and Add New handlers,
        // which read them from span.sortable, also work for chips added in this session
        function normalizeChip($chip) {
            if ($chip.length === 0 || $chip.is('[data-categoryid]'))
                return;

            var $source = chipSource($, $chip);
            if ($source.length === 0)
                return;

            $chip.attr('data-categoryid', $source.attr('data-categoryid'));
            $chip.attr('data-productgroupid', $source.attr('data-productgroupid'));
            $chip.removeData('categoryid productgroupid');
        }

        function reloadTabs() {
            var $chip = activeChip();
            if ($chip.length) {
                normalizeChip($chip);
                $chip.find('.edit-item-button').first().trigger('click');
                return;
            }

            if (pageGroupId() > 0)
                window.location.reload();
        }

        // category page: fill a missing groupId/categoryId in a vendor-sent CreateGroupItem
        $.ajaxPrefilter(function (options) {
            if (!samePath(options.url, createGroupItemUrl()) || typeof options.data !== 'string')
                return;

            var $source = chipSource($, activeChip());
            if ($source.length === 0)
                return;

            var params = new URLSearchParams(options.data);
            if (readInt(params.get('groupId')) > 0 && readInt(params.get('categoryId')) > 0)
                return;

            if (readInt(params.get('groupId')) <= 0)
                params.set('groupId', readInt($source.attr('data-productgroupid')));
            if (readInt(params.get('categoryId')) <= 0)
                params.set('categoryId', readInt($source.attr('data-categoryid')));

            options.data = params.toString();
        });

        $(document).ajaxSend(function (event, jqXhr, options) {
            if (!samePath(options.url, createGroupItemUrl()))
                return;

            createRequestsSent++;
            createRequestsPending++;
            jqXhr.always(function () {
                createRequestsPending--;
            });

            // vendor-sent and self-sent; deferred so the vendor's own done handler (which may
            // throw half way) runs first and its partial UI is replaced
            jqXhr.done(function (html) {
                if (typeof html === 'string' && html.indexOf('group-item-id') !== -1)
                    setTimeout(reloadTabs, 0);
            });
        });

        function createGroupItem() {
            var url = createGroupItemUrl();
            if (!url)
                return;

            var $source = chipSource($, activeChip());
            var categoryId = $source.length ? readInt($source.attr('data-categoryid')) : 0;
            // same precedence as the vendor: page #Id first, then the active chip
            var groupId = pageGroupId() || ($source.length ? readInt($source.attr('data-productgroupid')) : 0);

            if (groupId <= 0 || ($source.length && categoryId <= 0))
                return;

            var data = { groupId: groupId, categoryId: categoryId };
            if (typeof window.addAntiForgeryToken === 'function')
                data = window.addAntiForgeryToken(data);

            // the ajaxSend hook reloads the tabs on success
            $.ajax({ url: url, type: 'POST', data: data });
        }

        // capture phase: runs before Kendo and the vendor, even if they stop propagation
        document.addEventListener('click', function (event) {
            var target = event.target;
            if (!target || !target.closest)
                return;

            // pencil: make chip ids readable for the vendor handler before it runs
            var editButton = target.closest('.categories-sortable-list .edit-item-button');
            if (editButton) {
                normalizeChip($(editButton).closest('span.sortable'));
                return;
            }

            if (!isAddNewClick(target))
                return;

            normalizeChip(activeChip());
            var sentBeforeClick = createRequestsSent;

            setTimeout(function () {
                if (createRequestsSent !== sentBeforeClick || createRequestsPending > 0)
                    return;

                createGroupItem();
            }, 0);
        }, true);
    }

    function start() {
        if (!window.jQuery)
            return;

        initCategoryListFix(window.jQuery);
        initAddNewTabFix(window.jQuery);
    }

    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', start);
    else
        start();
})();
