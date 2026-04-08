using Microsoft.AspNetCore.Mvc;
using SV22T1020657.BusinessLayers;
using SV22T1020657.Models.Entities;

namespace SV22T1020657.Shop.Controllers
{
    public class ProfileController : Controller
    {
        private readonly UserService _service;

        public ProfileController(UserService service)
        {
            _service = service;
        }
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var user = _service.GetById(int.Parse(userId));
            return View(user);
        }
        public IActionResult Edit()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            var user = _service.GetById(int.Parse(userId));
            return View(user);
        }

        [HttpPost]
        public IActionResult Edit(User model)
        {
            _service.Update(model);
            HttpContext.Session.SetString("UserName", model.FullName);
            ViewBag.Success = "Cập nhật thành công!";
            return View(model);
        }
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("Login", "Account");

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không đúng";
                return View();
            }

            var result = _service.ChangePassword(int.Parse(userId), oldPassword, newPassword);

            if (!result)
            {
                ViewBag.Error = "Mật khẩu cũ không đúng";
                return View();
            }

            ViewBag.Success = "Đổi mật khẩu thành công!";
            return View();
        }
    }
}