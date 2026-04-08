using Microsoft.AspNetCore.Mvc;
using SV22T1020425.BusinessLayers;
using SV22T1020425.Models.Catalog;
using SV22T1020425.Models.Common;

namespace SV22T1020425.Shop.Controllers
{
    // Chức năng xem và tìm kiếm sản phẩm
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        // Hiển thị danh sách sản phẩm (Hỗ trợ lọc theo CategoryID từ URL)
        public async Task<IActionResult> Index(int CategoryID = 0)
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);

            if (input == null)
            {
                // Khởi tạo bộ lọc mặc định
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = CategoryID,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }
            else
            {
                input.PageSize = ApplicationContext.PageSize;

                // Ưu tiên danh mục mới nếu được truyền vào
                if (CategoryID > 0)
                {
                    input.CategoryID = CategoryID;
                    input.Page = 1;
                }
            }

            ViewBag.Categories = await CatalogDataService
                .ListCategoriesAsync(new PaginationSearchInput() { Page = 1, PageSize = 0 });

            return View(input);
        }

        // API tìm kiếm và phân trang (Trả về Partial View)
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);

            // Lưu trạng thái tìm kiếm vào Session
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            ViewBag.Categories = await CatalogDataService
                .ListCategoriesAsync(new PaginationSearchInput() { Page = 1, PageSize = 0 });

            return PartialView(result);
        }

        // Trang thông tin chi tiết sản phẩm
        public async Task<IActionResult> Details(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            // Lấy thêm thuộc tính và bộ sưu tập ảnh
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);

            return View(product);
        }
    }
}