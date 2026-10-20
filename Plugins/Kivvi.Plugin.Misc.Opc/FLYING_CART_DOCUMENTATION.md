# Flying Shopping Cart Widget - Pacific Theme

## Overview
A fixed-position shopping cart widget that stays on the left side of the screen (middle position) across all public pages. When items are in the cart, they are displayed in a dropdown panel. Clicking the checkout button takes users to the checkout page.

## Features
- **Fixed Position**: Located on the left side of the screen, vertically centered
- **Cart Badge**: Shows the number of items in the cart
- **Dropdown Panel**: Expands to show cart items with images, names, quantities, and prices
- **Checkout Button**: Prominently displayed, takes users directly to checkout
- **View Cart Button**: Alternative option to view full shopping cart
- **Auto-Update**: Automatically refreshes cart data every 30 seconds
- **Responsive Design**: Adapts to mobile devices with bottom sheet layout
- **Pacific Theme Design**: Uses Pacific theme colors and styling

## Files Created/Modified

### Component Files
1. **`Components/FlyingShoppingCartViewComponent.cs`** - View component to render the flying cart
2. **`Views/Shared/Components/FlyingShoppingCart/Default.cshtml`** - Main view template
3. **`Themes/Pacific/Views/Shared/Components/FlyingShoppingCart/Default.cshtml`** - Pacific theme specific view

### Styling
4. **`Themes/Pacific/Content/css/style.css`** - Added comprehensive CSS for flying cart (lines at end of file)
   - Responsive breakpoints for mobile, tablet, and desktop
   - Pacific theme color scheme integration
   - Smooth animations and transitions
   - Badge pulse animation on updates

### JavaScript
5. **`Themes/Pacific/Content/js/custom.js`** - Added FlyingCart JavaScript object
   - Toggle dropdown functionality
   - Auto-update every 30 seconds
   - Integration with existing cart operations
   - Keyboard support (ESC to close)

### Controller & Routes
6. **`Controllers/OpcController.cs`** - Added `GetFlyingCart()` action method
7. **`Infrastructure/RouteProvider.cs`** - Added `OpcGetFlyingCart` route

### Layout Integration
8. **`Themes/Pacific/Views/Shared/_Root.cshtml`** - Override of theme's _Root.cshtml within the plugin to integrate flying cart component

**IMPORTANT**: We override the theme's `_Root.cshtml` within the plugin structure (`Plugins/NopStation.Plugin.Misc.Opc/Themes/Pacific/Views/Shared/_Root.cshtml`). This is the correct NopCommerce approach - never modify theme files directly, always override from within the plugin.

## Usage

The flying cart appears automatically on all public pages for the Pacific theme. It:

1. **Displays cart count**: Shows number of items in the badge
2. **Opens on click**: Click the cart icon to view items
3. **Auto-updates**: Refreshes data when items are added/removed
4. **Navigation**: 
   - Click "CHECKOUT" button to go to checkout page
   - Click "VIEW CART" button to go to shopping cart page
   - Click outside or press ESC to close

## Technical Details

### Color Scheme (Pacific Theme)
- Primary: `#6680f0` (Pacific Gold)
- Hover: `#a88456` (Pacific Gold Hover)
- Accent: `#d4b883` (Pacific Gold Light)
- Text: `#444` (Dark), `#888` (Medium)
- Background: `#ffffff` (White), `#f3f3f3` (Page BG)

### Responsive Breakpoints
- **Desktop**: Full left sidebar widget (>1024px)
- **Tablet**: Smaller widget (768px - 1024px)
- **Mobile**: Bottom sheet panel (<768px)

### API Endpoints
- **GET** `/opc/getflyingcart` - Returns updated cart widget HTML

### Dependencies
- MiniShoppingCartModel (Nop.Web.Models.ShoppingCart)
- IShoppingCartModelFactory
- ShoppingCartSettings
- IPermissionService

## Future Enhancements
- Add animation when new items are added
- Add sound effect option
- Add mini product quick view
- Add quantity adjustment controls
- Add remove item button
- Add cart total with shipping estimate

## Notes
- The widget only appears when `MiniShoppingCartEnabled` setting is enabled
- Requires shopping cart permissions
- Uses the same data model as the header flyout cart
- Automatically integrates with existing AjaxCart operations
