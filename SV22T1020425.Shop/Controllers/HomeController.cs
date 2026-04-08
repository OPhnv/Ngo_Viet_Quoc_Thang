using Microsoft.AspNetCore.Mvc;
using SV22T1020425.BusinessLayers;
using SV22T1020425.Models.Catalog;
using SV22T1020425.Models.Common;
using SV22T1020425.Shop;

namespace SV22T1020425.Shop.Controllers
{
    public class HomeController : Controller
    {
        public async Task<IActionResult> Index(int categoryId = 0, string searchValue = "")
        {
            int pageSize = ApplicationContext.PageSize;
            var products = await CatalogDataService.ListProductsAsync(
                new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = pageSize,
                    CategoryID = categoryId,
                    SearchValue = searchValue
                });

            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 0
            });

            ViewBag.CurrentCategory = categoryId;
            ViewBag.SearchValue = searchValue;

            return View(products.DataItems);
        }
    }
}