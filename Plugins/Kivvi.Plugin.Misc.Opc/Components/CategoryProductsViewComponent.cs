using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Catalog;
using Nop.Web.Factories;
using Nop.Web.Framework.Components;

namespace Kivvi.Plugin.Misc.Opc.Components;

public class CategoryProductsViewComponent : NopViewComponent
{
    private readonly ICategoryService _categoryService;
    private readonly IProductService _productService;
    private readonly IProductModelFactory _productModelFactory;
    private readonly IStoreContext _storeContext;

    public CategoryProductsViewComponent(ICategoryService categoryService,
        IProductService productService,
        IProductModelFactory productModelFactory,
        IStoreContext storeContext)
    {
        _categoryService = categoryService;
        _productService = productService;
        _productModelFactory = productModelFactory;
        _storeContext = storeContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(int productId, int count = 8)
    {
        var productCategories = await _categoryService.GetProductCategoriesByProductIdAsync(productId);
        var categoryId = productCategories.OrderBy(pc => pc.DisplayOrder).FirstOrDefault()?.CategoryId ?? 0;
        if (categoryId == 0)
            return Content(string.Empty);

        var store = await _storeContext.GetCurrentStoreAsync();
        var searchResult = await _productService.SearchProductsAsync(
            pageIndex: 0,
            pageSize: count + 1,
            categoryIds: new List<int> { categoryId },
            storeId: store.Id,
            visibleIndividuallyOnly: true);

        var products = searchResult.Where(p => p.Id != productId).Take(count).ToList();
        if (!products.Any())
            return Content(string.Empty);

        var model = (await _productModelFactory.PrepareProductOverviewModelsAsync(products)).ToList();
        return View(model);
    }
}
