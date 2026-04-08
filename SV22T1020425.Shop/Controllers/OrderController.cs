using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020425.BusinessLayers;
using SV22T1020425.Models.Sales;

namespace SV22T1020425.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearchInput";
        private readonly ShoppingCartService _cartService;

        public OrderController(ShoppingCartService cartService)
        {
            _cartService = cartService;
        }

        // GIỎ HÀNG

        // Hiển thị trang giỏ hàng chính
        public async Task<IActionResult> Cart()
        {
            var user = User.GetUserData();
            if (user == null) return RedirectToAction("Login", "Account");

            int customerId = int.Parse(user.UserId);
            var cart = await _cartService.GetCartAsync(customerId);

            return View(cart);
        }

        // Load giỏ hàng mini (cho header/popup)
        public async Task<IActionResult> ShowCart()
        {
            var user = User.GetUserData();
            if (user == null) return PartialView(new List<ShoppingCartItem>());

            int customerId = int.Parse(user.UserId);
            var cart = await _cartService.GetCartAsync(customerId);

            return PartialView(cart);
        }

        // Thêm mới hoặc cộng dồn sản phẩm
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId, int quantity)
        {
            try
            {
                var user = User.GetUserData();
                if (user == null) return Json(new { code = 0, message = "Vui lòng đăng nhập" });

                int customerId = int.Parse(user.UserId);
                await _cartService.AddItemAsync(customerId, productId, quantity);

                return Json(new { code = 1, message = "Đã thêm vào giỏ hàng" });
            }
            catch (Exception ex)
            {
                return Json(new { code = 0, message = ex.Message });
            }
        }

        // Xóa sản phẩm (GET: hiển thị modal, POST: thực hiện xóa)
        public async Task<IActionResult> DeleteCartItem(int productId = 0)
        {
            try
            {
                var user = User.GetUserData();
                if (user == null) return Json(new ApiResult(0, "Vui lòng đăng nhập"));

                int customerId = int.Parse(user.UserId);

                if (Request.Method == "POST")
                {
                    if (productId <= 0) return Json(new ApiResult(0, "Dữ liệu sai"));
                    await _cartService.RemoveItemAsync(customerId, productId);
                    return Json(new ApiResult(1));
                }

                var cart = await _cartService.GetCartAsync(customerId);
                var item = cart.FirstOrDefault(x => x.ProductID == productId);
                return PartialView(item);
            }
            catch
            {
                return Json(new ApiResult(0, "Lỗi hệ thống"));
            }
        }

        // Xóa sạch giỏ hàng
        [HttpPost]
        public async Task<IActionResult> ClearCart()
        {
            var user = User.GetUserData();
            if (user == null) return Unauthorized();

            int customerId = int.Parse(user.UserId);
            await _cartService.ClearCartAsync(customerId);

            return Json(new ApiResult(1));
        }

        // Cập nhật số lượng trực tiếp
        [HttpPost]
        public async Task<IActionResult> UpdateCartItem(int productId, int quantity)
        {
            try
            {
                var user = User.GetUserData();
                if (user == null) return Unauthorized();

                int customerId = int.Parse(user.UserId);
                await _cartService.UpdateItemAsync(customerId, productId, quantity);

                return Json(new ApiResult(1));
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, ex.Message));
            }
        }

        // Lấy số lượng sản phẩm (hiển thị badge header)
        public async Task<IActionResult> GetCartCount()
        {
            var user = User.GetUserData();
            if (user == null) return Json(0);

            int customerId = int.Parse(user.UserId);
            int total = await _cartService.GetCartCountAsync(customerId);

            return Json(total);
        }

        // ĐẶT HÀNG

        // Hiển thị trang thanh toán (Ưu tiên hàng Mua ngay)
        public async Task<IActionResult> Checkout()
        {
            var user = User.GetUserData();
            if (user == null) return RedirectToAction("Login", "Account");

            int customerId = int.Parse(user.UserId);
            var buyNowCart = HttpContext.Session.GetObject<List<ShoppingCartItem>>("BuyNowCart");

            ViewBag.Provinces = await SelectListHelper.ProvincesAsync();

            // Trả về giỏ hàng tạm (Mua ngay) hoặc giỏ hàng chính
            return View(buyNowCart ?? await _cartService.GetCartAsync(customerId));
        }

        // Xử lý tạo đơn hàng từ DB hoặc Session
        [HttpPost]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> CreateOrder(string province, string address)
        {
            try
            {
                var user = User.GetUserData();
                if (user == null) return Json(new ApiResult(0, "Vui lòng đăng nhập"));

                int customerId = int.Parse(user.UserId);
                var buyNowCart = HttpContext.Session.GetObject<List<ShoppingCartItem>>("BuyNowCart");

                if (buyNowCart != null && buyNowCart.Count > 0)
                {
                    // Chuyển hàng từ Session vào DB để tạo đơn
                    await _cartService.ClearCartAsync(customerId);
                    foreach (var item in buyNowCart)
                    {
                        await _cartService.AddItemAsync(customerId, item.ProductID, item.Quantity);
                    }
                    HttpContext.Session.Remove("BuyNowCart");
                }

                int orderId = await SalesDataService.AddOrderFromCustomerAsync(customerId, province, address);
                return RedirectToAction("Details", new { id = orderId });
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, ex.Message));
            }
        }

        // QUẢN LÝ ĐƠN HÀNG

        // Trang lịch sử mua hàng
        public IActionResult Index()
        {
            var input = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 10,
                SearchValue = "",
                Status = 0
            };
            ViewBag.OrderStatuses = Enum.GetValues(typeof(OrderStatusEnum)).Cast<OrderStatusEnum>().ToList();
            return View(input);
        }

        // API Tìm kiếm đơn hàng (Partial View)
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            var user = User.GetUserData();
            if (user == null) return RedirectToAction("Login", "Account");

            int customerId = int.Parse(user.UserId);
            input.PageSize = 10;

            var result = await SalesDataService.ListOrdersByCustomerAsync(customerId, input);
            return PartialView(result);
        }

        // Xem chi tiết một đơn hàng
        public async Task<IActionResult> Details(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            int userId = int.Parse(userData.UserId);
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != userId) return RedirectToAction("Index");

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }

        // Theo dõi tiến độ đơn hàng
        public async Task<IActionResult> Status(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login", "Account");

            int userId = int.Parse(userData.UserId);
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != userId) return RedirectToAction("Index");

            return View(order);
        }

        // Khách hàng tự hủy đơn (chỉ áp dụng đơn hàng Mới)
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var userData = User.GetUserData();
            if (userData == null) return Json(new { code = 0, message = "Vui lòng đăng nhập" });

            int userId = int.Parse(userData.UserId);
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != userId) return Json(new { code = 0, message = "Không có quyền" });
            if (order.Status != OrderStatusEnum.New) return Json(new { code = 0, message = "Không thể hủy trạng thái này" });

            var ok = await SalesDataService.CancelOrderAsync(id);
            return Json(ok ? new { code = 1, orderId = id, message = "Hủy đơn thành công" } : new { code = 0, message = "Thao tác thất bại" });
        }

        // Xử lý Mua ngay (Lưu tạm vào Session)
        public async Task<IActionResult> BuyNow(int productId)
        {
            var user = User.GetUserData();
            if (user == null) return RedirectToAction("Login", "Account");

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null) return RedirectToAction("Index", "Product");

            var tempCart = new List<ShoppingCartItem>
            {
                new ShoppingCartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    Quantity = 1,
                    SalePrice = product.Price
                }
            };

            HttpContext.Session.SetObject("BuyNowCart", tempCart);
            return RedirectToAction("Checkout");
        }
    }
}