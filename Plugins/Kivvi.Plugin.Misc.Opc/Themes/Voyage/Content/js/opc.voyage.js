/*
** One page checkout - Voyage theme
**
** State / province picker with autocomplete and typo-tolerant ("fuzzy") search, built on the
** Select2 the checkout view already loads. The matcher is the one the Pacific theme used
** (Themes/Pacific/Content/js/custom.js), without Pacific's other behaviour.
**
** - the address partials are re-rendered over ajax, so pickers are (re)attached after every
**   ajax call
** - nothing is changed on attach: the preselected state (OPC setting "Default state / province")
**   is rendered server-side, and firing "change" here would auto-save the address on page load
** - picking a state fires the select's native "change", so the existing OPC handlers run as before
*/
(function ($) {
    'use strict';

    if (typeof $ === 'undefined') {
        return;
    }

    var STATE_SELECTOR = '#BillingNewAddress_StateProvinceId, #ShippingNewAddress_StateProvinceId';

    // Levenshtein edit distance - typo tolerance
    function levenshtein(a, b) {
        if (a === b) return 0;
        if (!a.length) return b.length;
        if (!b.length) return a.length;
        var prev = [];
        for (var j = 0; j <= b.length; j++) prev[j] = j;
        for (var i = 1; i <= a.length; i++) {
            var cur = [i];
            for (var k = 1; k <= b.length; k++) {
                var cost = a.charAt(i - 1) === b.charAt(k - 1) ? 0 : 1;
                cur[k] = Math.min(prev[k] + 1, cur[k - 1] + 1, prev[k - 1] + cost);
            }
            prev = cur;
        }
        return prev[b.length];
    }

    // Rank an option against the term. Higher is better; -1 means no match.
    function fuzzyScore(term, text) {
        term = (term || '').toLowerCase().trim();
        text = (text || '').toLowerCase();
        if (!term) return 0;
        if (text === term) return 100;
        if (text.indexOf(term) === 0) return 90;
        var words = text.split(/\s+/);
        for (var w = 0; w < words.length; w++) {
            if (words[w].indexOf(term) === 0) return 80;
        }
        if (text.indexOf(term) > -1) return 70;
        // letters of the term in order, gaps allowed ("dka" -> "dhaka")
        var si = 0;
        for (var i = 0; i < text.length && si < term.length; i++) {
            if (text.charAt(i) === term.charAt(si)) si++;
        }
        if (si === term.length) return 50;
        var best = levenshtein(term, text);
        for (var v = 0; v < words.length; v++) {
            best = Math.min(best, levenshtein(term, words[v]));
        }
        var threshold = term.length <= 4 ? 1 : 2;
        return best <= threshold ? 40 - best : -1;
    }

    function fuzzyMatcher(params, data) {
        if ($.trim(params.term) === '') return data;
        if (typeof data.text === 'undefined') return null;
        var score = fuzzyScore(params.term, data.text);
        if (score < 0) return null;
        data.score = score;
        return data;
    }

    // best matches first
    function fuzzySorter(data) {
        return data.slice().sort(function (a, b) {
            return (typeof b.score === 'number' ? b.score : 0) - (typeof a.score === 'number' ? a.score : 0);
        });
    }

    function attachStatePickers() {
        if (typeof $.fn.select2 === 'undefined') return;

        $(STATE_SELECTOR).each(function () {
            var $select = $(this);

            // the country handler rebuilds the options and then selects Billing/Shipping
            // .selectedStateId, which can be an id not in the list - nothing ends up selected.
            // A plain select still shows its first option, Select2 shows a blank box. Put back
            // the state the server rendered (data-opc-state), else the first option. No "change":
            // the value is what the form would post anyway.
            if ($select.val() === null || $select.find('option:selected').length === 0) {
                var rendered = String($select.attr('data-opc-state') || '');
                var $option = rendered ? $select.find('option[value="' + rendered + '"]') : $();
                ($option.length ? $option : $select.find('option').first()).prop('selected', true);
            }

            if ($select.hasClass('select2-hidden-accessible')) {
                // options may have been rebuilt by the country handler - refresh the shown text
                $select.trigger('change.select2');
                return;
            }
            $select.select2({
                width: '100%',
                matcher: fuzzyMatcher,
                sorter: fuzzySorter,
                minimumResultsForSearch: 0, // always show the search box
                dropdownCssClass: 'opc-voyage-select2-dropdown'
            });
        });
    }

    // put the cursor in the search box as soon as the list opens
    $(document).on('select2:open', STATE_SELECTOR, function () {
        var search = document.querySelector('.opc-voyage-select2-dropdown .select2-search__field');
        if (search) search.focus();
    });

    $(function () {
        attachStatePickers();
        // deferred: OPC callbacks that set the state value programmatically (.val(), no
        // change.select2) may still run after the global ajaxComplete fires
        $(document).ajaxComplete(function () {
            setTimeout(attachStatePickers, 0);
        });
    });
})(window.jQuery);
