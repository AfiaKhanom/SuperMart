// Progressive enhancement: wrap the storefront cart quantity input with - / + buttons.
(function ($) {
  'use strict';
  if (typeof $ === 'undefined') return;

  function buildStepper(input) {
    var $input = $(input);
    if ($input.data('kvQty')) return;
    $input.data('kvQty', true);

    var $wrap = $('<div class="kv-qty"></div>');
    var $minus = $('<button type="button" class="kv-qty-btn kv-qty-minus" aria-label="Decrease quantity">\u2212</button>');
    var $plus = $('<button type="button" class="kv-qty-btn kv-qty-plus" aria-label="Increase quantity">+</button>');

    $input.addClass('kv-qty-input').before($wrap);
    $wrap.append($minus).append($input).append($plus);

    function setValue(next) {
      if (isNaN(next) || next < 1) next = 1;
      $input.val(next);
      // reuse the theme's own handler which triggers the cart update
      $input.trigger('change');
    }

    $minus.on('click', function () {
      setValue(parseInt($input.val(), 10) - 1);
    });
    $plus.on('click', function () {
      setValue(parseInt($input.val(), 10) + 1);
    });
  }

  function initCartSteppers() {
    // scope strictly to cart-line quantity inputs (name="itemquantity{id}")
    $('.order-summary-content input.qty-input[name^="itemquantity"]').each(function () {
      // the OPC checkout renders its own stepper around this input
      // (.cart-quantity with .qty-button decrement/increment, wired to
      // ShoppingCart.cartQuantityChange). Wrapping it again stacked a second
      // set of +/- controls on top of the first.
      if ($(this).closest('.cart-quantity, .kv-qty').length) return;
      buildStepper(this);
    });
  }

  $(function () { initCartSteppers(); });
  // re-apply after the cart is refreshed via ajax
  $(document).ajaxComplete(function () { initCartSteppers(); });
})(jQuery);
