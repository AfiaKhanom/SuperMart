/**
 * Pacific Theme - OPC Custom JavaScript
 * Auto-generate email from phone number for billing and shipping address
 * Auto-select last used billing address to prevent duplicate addresses
 * 
 * OPTIMIZED VERSION - Prevents duplicate event listeners and multiple initializations
 */

(function ($) {
  'use strict';

  // Flag to prevent multiple initializations
  var isInitialized = false;

  // Function to initialize email auto-generation
  function initEmailAutoGeneration() {
    // Prevent multiple initializations
    if (isInitialized) {
      return;
    }
    isInitialized = true;

    console.log('[OPC Custom] Initializing...');

    // Hide email fields in billing and shipping address sections
    hideEmailField();

    // Setup phone number listeners for both billing and shipping (ONE TIME ONLY)
    setupEventListeners();

    // Auto-select existing billing address if available
    autoSelectExistingAddress();

    // Observe DOM changes for dynamic content
    observeBillingAddressChanges();
  }

  // Hide email field for both billing and shipping
  function hideEmailField() {
    // Hide email field in billing address form
    var billingEmailSelectors = [
      '#BillingNewAddress_Email',
      'input[name="BillingNewAddress.Email"]'
    ];

    billingEmailSelectors.forEach(function (selector) {
      var $emailField = $(selector);
      if ($emailField.length > 0) {
        $emailField.closest('.inputs').hide();
      }
    });

    // Hide email field in shipping address form
    var shippingEmailSelectors = [
      '#ShippingNewAddress_Email',
      'input[name="ShippingNewAddress.Email"]'
    ];

    shippingEmailSelectors.forEach(function (selector) {
      var $emailField = $(selector);
      if ($emailField.length > 0) {
        $emailField.closest('.inputs').hide();
      }
    });
  }

  // Auto-select existing billing address
  function autoSelectExistingAddress() {
    var $billingSelect = $('#billing-address-select');

    if ($billingSelect.length > 0) {
      var $options = $billingSelect.find('option');

      // Check if there are existing addresses (more than just "New Address" option)
      if ($options.length > 1) {
        // Find the first non-empty option (existing address)
        var $firstAddress = $options.filter(function () {
          return $(this).val() !== '' && $(this).val() !== '0';
        }).first();

        if ($firstAddress.length > 0) {
          // Select the first existing address
          $billingSelect.val($firstAddress.val());
          // Trigger change event to notify OPC
          $billingSelect.trigger('change');
          console.log('[OPC Custom] Auto-selected existing billing address:', $firstAddress.val());
        }
      }
    }
  }

  // Levenshtein edit distance - used for typo-tolerant matching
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
    if (best <= threshold) return 40 - best;
    return -1;
  }

  // Fuzzy search matcher for Select2 (typo-tolerant, attaches a score for sorting)
  function fuzzyMatcher(params, data) {
    if ($.trim(params.term) === '') {
      return data;
    }
    if (typeof data.text === 'undefined') {
      return null;
    }
    var score = fuzzyScore(params.term, data.text);
    if (score < 0) {
      return null;
    }
    data.score = score;
    return data;
  }

  // Order matched results so the best fuzzy matches appear first
  function fuzzySorter(data) {
    return data.slice().sort(function (a, b) {
      return (typeof b.score === 'number' ? b.score : 0) - (typeof a.score === 'number' ? a.score : 0);
    });
  }

  // Initialize Select2 with fuzzy search for State/Province dropdown
  // Default the given State/Province select to "Dhaka" when nothing is selected yet
  function defaultSelectDhaka($select) {
    if (!$select || $select.length === 0) {
      return;
    }

    var currentVal = $select.val();
    if (currentVal && currentVal !== '' && currentVal !== '0') {
      return;
    }

    var $dhakaOption = $select.find('option').filter(function () {
      return $(this).text().trim().toLowerCase() === 'dhaka';
    }).first();

    if ($dhakaOption.length > 0) {
      var dhakaValue = $dhakaOption.val();
      $select.val(dhakaValue);

      if ($select.hasClass('select2-hidden-accessible')) {
        $select.trigger('change.select2');
      }

      $select.trigger('change');

      // The 'change' delegated handler may not be registered yet at this point
      // (defaultSelectDhaka runs during Select2 init, before setupEventListeners
      // finishes binding it), so drive the shipping-method load directly too.
      autoSaveShippingAddress();
      loadShippingMethodByStateProvince(dhakaValue);
    }
  }

  function initStateProvinceSelect2() {
    // Check if jQuery and Select2 are loaded
    if (typeof $ === 'undefined') {
      console.error('[OPC Custom] jQuery is not loaded!');
      return;
    }
    
    if (typeof $.fn.select2 === 'undefined') {
      console.error('[OPC Custom] Select2 is not loaded!');
      setTimeout(initStateProvinceSelect2, 500); // Retry after 500ms
      return;
    }
    
    console.log('[OPC Custom] jQuery and Select2 are loaded. Initializing...');
    
    var $stateSelect = $('#ShippingNewAddress_StateProvinceId');
    
    console.log('[OPC Custom] Found ShippingNewAddress_StateProvinceId:', $stateSelect.length);
    
    if ($stateSelect.length > 0 && !$stateSelect.hasClass('select2-hidden-accessible')) {
      $stateSelect.select2({
        placeholder: 'Select a city',
        allowClear: false,
        width: '100%',
        matcher: fuzzyMatcher,
        sorter: fuzzySorter,
        minimumResultsForSearch: 0, // Always show search box
        dropdownAutoWidth: false
      });

      console.log('[OPC Custom] Select2 initialized for State/Province dropdown with fuzzy search');
    } else if ($stateSelect.hasClass('select2-hidden-accessible')) {
      console.log('[OPC Custom] Select2 already initialized for ShippingNewAddress_StateProvinceId');
    }

    defaultSelectDhaka($stateSelect);

    // Also initialize for Billing Address if present
    var $billingStateSelect = $('#BillingNewAddress_StateProvinceId');
    console.log('[OPC Custom] Found BillingNewAddress_StateProvinceId:', $billingStateSelect.length);
    
    if ($billingStateSelect.length > 0 && !$billingStateSelect.hasClass('select2-hidden-accessible')) {
      $billingStateSelect.select2({
        placeholder: 'Select a city',
        allowClear: false,
        width: '100%',
        matcher: fuzzyMatcher,
        sorter: fuzzySorter,
        minimumResultsForSearch: 0,
        dropdownAutoWidth: false
      });

      console.log('[OPC Custom] Select2 initialized for Billing State/Province dropdown with fuzzy search');
    } else if ($billingStateSelect.hasClass('select2-hidden-accessible')) {
      console.log('[OPC Custom] Select2 already initialized for BillingNewAddress_StateProvinceId');
    }
  }

  // The saved-address pickers ("Select a shipping address from your address book...") are plain
  // selects, so their option list is drawn by the OS and cannot follow the checkout styling.
  // Select2 replaces the list with markup the theme can skin, the same way the city field works.
  function initAddressSelect2() {
    if (typeof $ === 'undefined' || typeof $.fn.select2 === 'undefined') {
      return;
    }

    $('#shipping-address-select, #billing-address-select').each(function () {
      var $select = $(this);
      if ($select.hasClass('select2-hidden-accessible')) {
        return;
      }

      $select.select2({
        allowClear: false,
        width: '100%',
        matcher: fuzzyMatcher,
        sorter: fuzzySorter,
        //a short address book needs no search box; a long one gets it back
        minimumResultsForSearch: $select.find('option').length > 6 ? 0 : Infinity,
        dropdownAutoWidth: false
      });
    });
  }

  // Setup all event listeners - CALLED ONLY ONCE
  function setupEventListeners() {
    // Initialize Select2 for State/Province dropdown
    initStateProvinceSelect2();
    initAddressSelect2();

    //the address step is re-rendered over ajax, which replaces the select element
    $(document).ajaxComplete(function () {
      initAddressSelect2();
    });
    
    // Also retry after a delay to catch dynamically loaded elements
    setTimeout(function() {
      initStateProvinceSelect2();
    }, 1000);

    // === BILLING PHONE NUMBER ===
    // Use 'input' only (not blur/change) to avoid duplicate triggers
    $(document).on('input', '#BillingNewAddress_PhoneNumber', function () {
      var phoneNumber = $(this).val().trim();

      if (phoneNumber) {
        // Generate email from phone number
        var generatedEmail = phoneNumber + '@local.com';
        $('#BillingNewAddress_Email').val(generatedEmail);

        // Auto-save billing address after phone is entered
        autoSaveBillingAddress();
      }
    });

    // === BILLING OTHER FIELDS ===
    $(document).on('blur', '#BillingNewAddress_FirstName, #BillingNewAddress_LastName, #BillingNewAddress_Address1, #BillingNewAddress_City, #BillingNewAddress_ZipPostalCode, #BillingNewAddress_CountryId', function () {
      autoSaveBillingAddress();
    });

    // === SHIPPING PHONE NUMBER ===
    // Use 'input' only (not blur/change) to avoid duplicate triggers
    $(document).on('input', '#ShippingNewAddress_PhoneNumber', function () {
      var phoneNumber = $(this).val().trim();

      if (phoneNumber) {
        // Generate email from phone number
        var generatedEmail = phoneNumber + '@local.com';
        $('#ShippingNewAddress_Email').val(generatedEmail);

        // Auto-save shipping address after phone is entered
        autoSaveShippingAddress();
      }
    });

    // === SHIPPING OTHER FIELDS ===
    $(document).on('blur', '#ShippingNewAddress_FirstName, #ShippingNewAddress_LastName, #ShippingNewAddress_Address1, #ShippingNewAddress_City, #ShippingNewAddress_ZipPostalCode, #ShippingNewAddress_CountryId', function () {
      autoSaveShippingAddress();
    });

    // === STATE/PROVINCE CHANGE ===
    $(document).on('change', '#ShippingNewAddress_StateProvinceId', function () {
      var selectedStateProvinceId = $(this).val();
      console.log('[OPC Custom] StateProvinceId changed:', selectedStateProvinceId);
      
      // First, auto-save the address with the new state/province
      autoSaveShippingAddress();
      
      // Then load shipping methods by StateProvinceId
      if (selectedStateProvinceId && selectedStateProvinceId !== '') {
        loadShippingMethodByStateProvince(selectedStateProvinceId);
      }
    });

    console.log('[OPC Custom] Event listeners attached');
  }

  // Load shipping methods by StateProvinceId
  function loadShippingMethodByStateProvince(stateProvinceId) {
    console.log('[OPC Custom] Loading shipping methods for StateProvinceId:', stateProvinceId);
    
    // Show loader if available
    if ($('#loader').length) {
      $('#loader').show();
    }
    
    $.ajax({
      url: '/opc/loadshippingmethodbystateprovince',
      type: 'GET',
      data: { stateProvinceId: stateProvinceId },
      success: function(response) {
        console.log('[OPC Custom] Shipping methods loaded successfully');
        
        if (response && response.update_section) {
          // Update shipping method section with new HTML
          var $shippingMethodContainer = $('#checkout-shipping-method-load');
          if ($shippingMethodContainer.length > 0 && response.update_section.html) {
            $shippingMethodContainer.html(response.update_section.html);
            
            // Auto-select the first available shipping method
            setTimeout(function() {
              var $firstShippingMethod = $('input[name="shippingoption"]:first');
              if ($firstShippingMethod.length > 0 && !$('input[name="shippingoption"]:checked').length) {
                $firstShippingMethod.prop('checked', true).trigger('change');
                console.log('[OPC Custom] Auto-selected first shipping method');
              }
            }, 200);
            
            // Update order totals
            if (typeof ConfirmOrder !== 'undefined' && typeof ConfirmOrder.loadOrderTotal === 'function') {
              ConfirmOrder.loadOrderTotal();
            }
          }
        }
      },
      error: function(xhr, status, error) {
        console.error('[OPC Custom] Error loading shipping methods:', error);
        alert('Error loading shipping methods. Please try again.');
      },
      complete: function() {
        // Hide loader
        if ($('#loader').length) {
          $('#loader').hide();
        }
      }
    });
  }

  // Auto-save billing address
  function autoSaveBillingAddress() {
    // Debounce to avoid multiple rapid saves
    if (window.billingAddressSaveTimeout) {
      clearTimeout(window.billingAddressSaveTimeout);
    }

    window.billingAddressSaveTimeout = setTimeout(function () {
      // Check if we have minimum required fields filled
      var firstName = $('#BillingNewAddress_FirstName').val();
      var lastName = $('#BillingNewAddress_LastName').val();
      var phone = $('#BillingNewAddress_PhoneNumber').val();
      var email = $('#BillingNewAddress_Email').val();

      if (firstName && lastName && phone && email) {
        console.log('[OPC Custom] Auto-saving billing address...');

        // Call the Billing.modifyAddress() function from OPC
        if (typeof Billing !== 'undefined' && typeof Billing.modifyAddress === 'function') {
          Billing.modifyAddress().then(function (response) {
            if (response && !response.error) {
              console.log('[OPC Custom] Billing address saved successfully');

              // Update the billing address dropdown to reflect the saved address
              if (response.addressId) {
                var $select = $('#billing-address-select');
                if ($select.length > 0) {
                  $select.val(response.addressId);
                }
              }

              // Update order totals after address save
              if (typeof ConfirmOrder !== 'undefined' && typeof ConfirmOrder.loadOrderTotal === 'function') {
                ConfirmOrder.loadOrderTotal();
              }
            }
          }).catch(function (error) {
            console.error('[OPC Custom] Failed to save billing address:', error);
          });
        }
      }
    }, 1000); // Wait 1 second after last input before saving
  }

  // Auto-save shipping address
  function autoSaveShippingAddress() {
    // Debounce to avoid multiple rapid saves
    if (window.shippingAddressSaveTimeout) {
      clearTimeout(window.shippingAddressSaveTimeout);
    }

    window.shippingAddressSaveTimeout = setTimeout(function () {
      // Check if we have minimum required fields filled
      var firstName = $('#ShippingNewAddress_FirstName').val();
      var lastName = $('#ShippingNewAddress_Address').val();
      var phone = $('#ShippingNewAddress_PhoneNumber').val();

      if (firstName && lastName && phone) {
        console.log('[OPC Custom] Auto-saving shipping address...');

        // Call the Shipping.modifyAddress() function from OPC
        if (typeof Shipping !== 'undefined' && typeof Shipping.modifyAddress === 'function') {
          Shipping.modifyAddress().then(function (response) {
            if (response && !response.error) {
              console.log('[OPC Custom] Shipping address saved successfully');

              // Update the shipping address dropdown to reflect the saved address
              if (response.addressId) {
                var $select = $('#shipping-address-select');
                if ($select.length > 0) {
                  $select.val(response.addressId);
                }
              }

              // Update order totals and shipping methods after address save
              if (typeof ShippingMethod !== 'undefined' && typeof ShippingMethod.loadShippingMethod === 'function') {
                ShippingMethod.loadShippingMethod().then(function () {
                  if (typeof ConfirmOrder !== 'undefined' && typeof ConfirmOrder.loadOrderTotal === 'function') {
                    ConfirmOrder.loadOrderTotal();
                  }
                });
              }
            }
          }).catch(function (error) {
            console.error('[OPC Custom] Failed to save shipping address:', error);
          });
        }
      }
    }, 1000); // Wait 1 second after last input before saving
  }

  // Re-initialize when billing/shipping address form is loaded dynamically
  function observeBillingAddressChanges() {
    var targetNode = document.querySelector('.spc-collumn.left') || document.querySelector('.opc');

    if (targetNode) {
      var observer = new MutationObserver(function (mutations) {
        // Only hide email fields on DOM changes, don't re-attach listeners
        hideEmailField();
        
        // Re-initialize Select2 for State/Province dropdowns when form is dynamically loaded
        setTimeout(function() {
          initStateProvinceSelect2();
        }, 100);
      });

      var config = { childList: true, subtree: true };
      observer.observe(targetNode, config);
    }
  }

  // Keep the Confirm button's text in sync with the current order total
  function updateConfirmButtonText() {
    var $btn = $('#confirm-order-button');
    if ($btn.length === 0) {
      return;
    }

    var totalText = $('.order-total .value-summary').first().text().trim();
    if (totalText) {
      $btn.text('Confirm ( ' + totalText + ' )');
    }
  }

  $(document).on('order-total-loaded', updateConfirmButtonText);

  // Initialize ONCE on document ready
  $(document).ready(function () {
    initEmailAutoGeneration();
    updateConfirmButtonText();
  });

})(jQuery);

/* ================================================================
   FLYING SHOPPING CART - PACIFIC THEME
   JavaScript Functionality
   ================================================================ */

var FlyingCart = {
  initialized: false,
  updateInterval: null,
  flyOutCartUrl: '',

  init: function (flyOutCartUrl) {
    if (this.initialized) return;
    
    this.flyOutCartUrl = flyOutCartUrl;
    this.initialized = true;
    
    this.bindEvents();
    this.startAutoUpdate();
    
    console.log('Flying Cart initialized');
  },

  bindEvents: function () {
    var self = this;
    
    // Toggle dropdown on icon click
    $(document).on('click', '#flying-cart-toggle', function (e) {
      e.preventDefault();
      e.stopPropagation();
      self.toggleDropdown();
    });

    // Close dropdown on close button click
    $(document).on('click', '#flying-cart-close', function (e) {
      e.preventDefault();
      e.stopPropagation();
      self.closeDropdown();
    });

    // Close dropdown when clicking outside
    $(document).on('click', function (e) {
      if (!$(e.target).closest('.flying-cart-widget').length) {
        self.closeDropdown();
      }
    });

    // Prevent dropdown close when clicking inside
    $(document).on('click', '#flying-cart-dropdown', function (e) {
      e.stopPropagation();
    });

    // Close on ESC key
    $(document).on('keydown', function (e) {
      if (e.keyCode === 27) { // ESC key
        self.closeDropdown();
      }
    });
  },

  toggleDropdown: function () {
    var $dropdown = $('#flying-cart-dropdown');
    
    if ($dropdown.hasClass('active')) {
      this.closeDropdown();
    } else {
      this.openDropdown();
    }
  },

  openDropdown: function () {
    var $dropdown = $('#flying-cart-dropdown');
    $dropdown.addClass('active');
    
    // Refresh cart data when opening
    this.updateCart();
  },

  closeDropdown: function () {
    var $dropdown = $('#flying-cart-dropdown');
    $dropdown.removeClass('active');
  },

  updateCart: function () {
    var self = this;
    
    if (!this.flyOutCartUrl) {
      console.warn('Flying Cart: flyOutCartUrl not set');
      return;
    }

    $.ajax({
      url: this.flyOutCartUrl,
      type: 'GET',
      cache: false,
      success: function (response) {
        if (response) {
          // Replace the entire flying cart widget
          var $newWidget = $(response);
          $('#flying-cart-widget').replaceWith($newWidget);
          
          // Add pulse animation to badge
          $('#flying-cart-badge').addClass('pulse');
          setTimeout(function () {
            $('#flying-cart-badge').removeClass('pulse');
          }, 500);
          
          console.log('Flying Cart updated successfully');
        }
      },
      error: function (xhr, status, error) {
        console.error('Flying Cart update failed:', error);
      }
    });
  },

  startAutoUpdate: function () {
    var self = this;
    
    // Update cart every 30 seconds
    this.updateInterval = setInterval(function () {
      self.updateCart();
    }, 30000);
  },

  stopAutoUpdate: function () {
    if (this.updateInterval) {
      clearInterval(this.updateInterval);
      this.updateInterval = null;
    }
  },

  // Method to be called after adding/removing items from cart
  refresh: function () {
    this.updateCart();
  }
};

// Initialize Flying Cart when document is ready
$(document).ready(function () {
  // Get the flyout cart URL from the OPC GetFlyOutCart route
  var flyOutCartUrl = '/opc/GetFlyOutCart'; // Default URL
  
  // Try to get the URL from page context if available
  if (typeof opcFlyOutCartUrl !== 'undefined') {
    flyOutCartUrl = opcFlyOutCartUrl;
  }
  
  FlyingCart.init(flyOutCartUrl);
});

// Hook into existing cart operations to refresh flying cart
$(document).ready(function () {
  // Monitor ShoppingCart operations if they exist
  if (typeof ShoppingCart !== 'undefined') {
    // Override or extend existing cart methods
    var originalUpdateCartItem = ShoppingCart.UpdateShoppingCartItem;
    if (originalUpdateCartItem) {
      ShoppingCart.UpdateShoppingCartItem = function () {
        var result = originalUpdateCartItem.apply(this, arguments);
        // Refresh flying cart after update
        setTimeout(function () {
          FlyingCart.refresh();
        }, 500);
        return result;
      };
    }

    var originalDeleteCartItem = ShoppingCart.DeleteCartItem;
    if (originalDeleteCartItem) {
      ShoppingCart.DeleteCartItem = function () {
        var result = originalDeleteCartItem.apply(this, arguments);
        // Refresh flying cart after delete
        setTimeout(function () {
          FlyingCart.refresh();
        }, 500);
        return result;
      };
    }
  }

  // Monitor AjaxCart operations if they exist
  if (typeof AjaxCart !== 'undefined') {
    var originalSuccess = AjaxCart.success;
    if (originalSuccess) {
      AjaxCart.success = function () {
        var result = originalSuccess.apply(this, arguments);
        // Refresh flying cart after cart change
        setTimeout(function () {
          FlyingCart.refresh();
        }, 500);
        return result;
      };
    }
  }
});

/**
 * Confirm bar placement (phones).
 *
 * On a phone the bar has to be visible from the top of the checkout, not only once you scroll down
 * to where the button sits - and position:sticky cannot do that. Sticky only holds an element in
 * view once its own place in the flow reaches the viewport; it never pulls it up early. So the bar
 * is position:fixed on phones.
 *
 * Fixed, though, resolves against the nearest ancestor carrying a transform/filter/perspective
 * rather than the viewport, and on this page one of them does: the bar came out sized to that
 * ancestor (running off the right edge) and pinned to its bottom, so it disappeared as the page
 * scrolled. Re-parenting the button to <body> removes every such ancestor, and fixed then means
 * fixed. The button is not inside any <form> - it acts through its own onclick - so moving it
 * changes nothing but its position.
 *
 * Desktop keeps the original markup position, so the two-column layout is untouched.
 */
(function ($) {
  'use strict';

  var PHONE_QUERY = '(max-width: 767px)';
  var placeholder = null;

  function placeConfirmButton() {
    var button = document.getElementById('confirm-order-button');

    if (!button) return;

    if (window.matchMedia(PHONE_QUERY).matches) {
      if (button.parentElement === document.body) return;

      // remember where it came from so the desktop layout can be restored
      if (!placeholder) {
        placeholder = document.createComment('confirm-order-button');
        button.parentElement.insertBefore(placeholder, button);
      }
      document.body.appendChild(button);
    } else if (placeholder && placeholder.parentElement && button.parentElement === document.body) {
      placeholder.parentElement.insertBefore(button, placeholder);
    }
  }

  $(placeConfirmButton);
  $(window).on('resize', placeConfirmButton);
})(jQuery);
