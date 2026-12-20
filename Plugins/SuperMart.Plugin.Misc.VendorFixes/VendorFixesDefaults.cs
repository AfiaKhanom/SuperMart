namespace SuperMart.Plugin.Misc.VendorFixes;

/// <summary>
/// Constants for the SuperMart vendor fixes plugin
/// </summary>
public static class VendorFixesDefaults
{
    /// <summary>
    /// Plugin system name
    /// </summary>
    public static string SystemName => "SuperMart.Plugin.Misc.VendorFixes";

    /// <summary>
    /// Smart Product Collections category settings page: area route value
    /// </summary>
    public static string SpcCategorySettingsArea => "Admin";

    /// <summary>
    /// Smart Product Collections category settings page: controller route value
    /// </summary>
    public static string SpcCategorySettingsController => "CategoriesProductCollectionsAdmin";

    /// <summary>
    /// Smart Product Collections category settings page: action route value
    /// </summary>
    public static string SpcCategorySettingsAction => "Settings";

    /// <summary>
    /// Smart Product Collections custom collection edit page: controller route value
    /// </summary>
    public static string SpcCustomCollectionController => "CustomProductCollectionsAdmin";

    /// <summary>
    /// Smart Product Collections custom collection edit page: action route value
    /// </summary>
    public static string SpcCustomCollectionEditAction => "UpdateProductsGroup";

    /// <summary>
    /// Smart Product Collections category groups / Tab Builder fix script
    /// </summary>
    public static string SpcCategoryGroupsFixScriptPath =>
        "~/Plugins/SuperMart.Plugin.Misc.VendorFixes/Content/Scripts/spc-category-groups-fix.js";

    /// <summary>
    /// Product details page: controller route value
    /// </summary>
    public static string ProductDetailsController => "Product";

    /// <summary>
    /// Product details page: action route value
    /// </summary>
    public static string ProductDetailsAction => "ProductDetails";

    /// <summary>
    /// Stylesheet that hides the product attribute titles on the product details page
    /// </summary>
    public static string ProductDetailsHideAttributeTitleCssPath =>
        "~/Plugins/SuperMart.Plugin.Misc.VendorFixes/Content/Styles/product-details-hide-attribute-title.css";

    /// <summary>
    /// Stylesheet for Overview and Specifications under the SKU on the product details page
    /// </summary>
    public static string ProductDetailsUnderSkuCssPath =>
        "~/Plugins/SuperMart.Plugin.Misc.VendorFixes/Content/Styles/product-details-under-sku.css";

    /// <summary>
    /// Name of the partial view that shows the SKU, manufacturer part number, GTIN and vendor
    /// </summary>
    public static string SkuPartialViewName => "_SKU_Man_GTIN_Ven";

    /// <summary>
    /// The plugin's version of the SKU partial view
    /// </summary>
    public static string SkuPartialViewPath =>
        "/Plugins/SuperMart.Plugin.Misc.VendorFixes/Views/Product/_SKU_Man_GTIN_Ven.cshtml";

    /// <summary>
    /// Core's SKU partial view, rendered by the plugin's version
    /// </summary>
    public static string CoreSkuPartialViewPath => "~/Views/Product/_SKU_Man_GTIN_Ven.cshtml";
}
