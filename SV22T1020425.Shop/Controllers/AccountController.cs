using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020425.BusinessLayers;
using SV22T1020425.Models.Partner;

namespace SV22T1020425.Shop.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            // 1. Kiểm tra đầu vào
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // 2. Xác thực
            var user = await CustomerAccountService.AuthorizeAsync(username, password);
            if (user == null)
            {
                ViewBag.Error = "Sai tài khoản hoặc mật khẩu";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // 3. Thiết lập phiên đăng nhập
            var webUser = new WebUserData
            {
                UserId = user.UserId,
                UserName = user.UserName,
                DisplayName = user.DisplayName,
                Email = user.Email,
                Photo = user.Photo,
                Roles = string.IsNullOrEmpty(user.RoleNames)
                ? new List<string>()
                : user.RoleNames.Split(';').ToList()
            };

            var principal = webUser.CreatePrincipal();

            await HttpContext.SignInAsync(
                "ShopScheme",
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = false,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            // 4. Chuyển hướng
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (userData == null)
                return RedirectToAction("Login", "Account");

            int customerId = int.Parse(userData.UserId);
            var customer = await PartnerDataService.GetCustomerAsync(customerId);

            if (customer == null)
                return RedirectToAction("Login", "Account");
            return View(customer);
        }

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = User.GetUserData();
            if (user == null)
                return RedirectToAction("Login");

            int customerId = int.Parse(user.UserId);
            var customer = await PartnerDataService.GetCustomerAsync(customerId);

            ViewBag.Provinces = await SelectListHelper.ProvincesAsync();

            return View(customer); // Lấy data khách hàng
        }

        [HttpPost]
        public async Task<IActionResult> EditProfile(Customer model)
        {
            try
            {
                var user = User.GetUserData();
                if (user == null) return RedirectToAction("Login");

                int customerId = int.Parse(user.UserId);
                var current = await PartnerDataService.GetCustomerAsync(customerId);
                if (current == null) return RedirectToAction("Login");

                model.CustomerID = customerId;
                model.IsLocked = current.IsLocked;

                await PartnerDataService.UpdateCustomerAsync(model);

                TempData["Success"] = "Cập nhật thành công!";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                ViewBag.Provinces = await SelectListHelper.ProvincesAsync();
                return View(model);
            }
        }

        public IActionResult AccessDenied() => View();

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            ViewBag.Provinces = await SelectListHelper.ProvincesAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(string email, string password, string confirmPassword,
                                          string customerName, string contactName, string province)
        {
            // Kiểm tra dữ liệu
            if (string.IsNullOrWhiteSpace(customerName))
            {
                ViewBag.Error = "Vui lòng nhập tên khách hàng";
                return View();
            }

            if (string.IsNullOrWhiteSpace(contactName))
            {
                ViewBag.Error = "Vui lòng nhập tên liên hệ";
                return View();
            }
            if (string.IsNullOrWhiteSpace(province))
            {
                ViewBag.Error = "Vui lòng chọn tỉnh/thành";
                ViewBag.Provinces = await SelectListHelper.ProvincesAsync(); // Nạp lại danh sách
                return View();
            }
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Vui lòng nhập email";
                return View();
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng nhập mật khẩu";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp";
                return View();
            }

            var isValid = await PartnerDataService.ValidateCustomerEmailAsync(email);
            if (!isValid)
            {
                ViewBag.Error = "Email đã được sử dụng";
                return View();
            }

            // Thực hiện đăng ký
            var result = await CustomerAccountService.RegisterAsync(email, password, customerName, contactName, province);

            if (!result)
            {
                ViewBag.Error = "Đăng ký thất bại";
                return View();
            }

            TempData["Success"] = "Đăng ký thành công!";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            try
            {
                var userData = User.GetUserData();
                if (userData == null) return RedirectToAction("Login");

                var username = userData?.UserName;
                if (string.IsNullOrEmpty(username))
                {
                    ModelState.AddModelError("", "Không xác định được tài khoản");
                    return View();
                }

                // Kiểm tra logic
                bool hasError = false;

                if (string.IsNullOrWhiteSpace(currentPassword))
                {
                    ModelState.AddModelError("currentPassword", "Nhập mật khẩu hiện tại");
                    hasError = true;
                }

                if (string.IsNullOrWhiteSpace(newPassword))
                {
                    ModelState.AddModelError("newPassword", "Nhập mật khẩu mới");
                    hasError = true;
                }
                else if (newPassword.Length < 6)
                {
                    ModelState.AddModelError("newPassword", "Mật khẩu tối thiểu 6 ký tự");
                    hasError = true;
                }

                if (newPassword != confirmPassword)
                {
                    ModelState.AddModelError("confirmPassword", "Mật khẩu không khớp");
                    hasError = true;
                }

                if (hasError || !ModelState.IsValid) return View();

                // Cập nhật mật khẩu
                var result = await CustomerAccountService.ChangePasswordAsync(username, currentPassword, newPassword);

                if (!result)
                {
                    ModelState.AddModelError("", "Mật khẩu cũ không chính xác");
                    return View();
                }

                // Hoàn tất và đăng xuất
                TempData["Success"] = "Đổi mật khẩu thành công. Hãy đăng nhập lại!";
                await HttpContext.SignOutAsync();
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi hệ thống, thử lại sau");
                return View();
            }
        }
    }
}