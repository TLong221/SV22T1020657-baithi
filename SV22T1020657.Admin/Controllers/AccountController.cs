using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020657.Admin;
using SV22T1020657.Models.Security;
using System.Threading.Tasks;
using SV22T1020657.Admin.AppCodes;
using System.Security.Claims;

namespace SV22T1020657.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến tài khoản
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            // 1. Kiểm tra đầu vào rỗng
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ email và mật khẩu.");
                return View();
            }

            // 2. Gọi hàm xác thực từ Database (SecurityDataServer đã xử lý MD5 bên trong)
            var userAccount = await SecurityDataServer.AuthenticateEmployeeAsync(username, password);

            // 3. KIỂM TRA QUAN TRỌNG: Nếu sai Pass hoặc User, biến này sẽ NULL
            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không chính xác.");
                return View();
            }

            // 4. CHUẨN BỊ THÔNG TIN ĐĂNG NHẬP (Sử dụng dữ liệu thật từ DB)
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                Email = userAccount.Email,
                DisplayName = userAccount.DisplayName,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList()
            };

            // Tạo danh tính (Principal)
            var principal = userData.CreatePrincipal();

            // 5. TRAO CHỨNG NHẬN (SignIn): Lưu Cookie vào trình duyệt
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            // 1. Lấy thông tin user đang đăng nhập
            var userData = User.GetUserData();
            if (userData == null) return RedirectToAction("Login");

            // 2. Kiểm tra rỗng
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin.");
                return View();
            }

            // 3. Kiểm tra mật khẩu cũ có đúng không (Quan trọng)
           
            var userCheck = await SecurityDataServer.AuthenticateEmployeeAsync(userData.Email, oldPassword);
            if (userCheck == null)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không chính xác.");
                return View();
            }

            // 4. Kiểm tra khớp mật khẩu mới
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Xác nhận mật khẩu mới không khớp.");
                return View();
            }

            // 5. THỰC HIỆN ĐỔI TRONG DATABASE
            bool isUpdated = await SecurityDataServer.ChangePasswordAsync(userData.Email, newPassword);

            if (isUpdated)
            {
                ViewBag.Success = "Đổi mật khẩu thành công! Hãy thử đăng xuất và đăng nhập lại bằng mật khẩu mới.";
            }
            else
            {
                ModelState.AddModelError("Error", "Có lỗi xảy ra, vui lòng thử lại sau.");
            }

            return View();
        }
    }
}