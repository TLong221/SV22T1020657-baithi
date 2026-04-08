using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020657.Admin.AppCodes;
using SV22T1020657.BusinessLayers;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Partner;

namespace SV22T1020657.Admin.Controllers
{
    [Authorize]
    public class ShipperController : Controller
    {
        /// <summary>
        /// Tên của biến dùng để lưu điều kiện tìm kiếm Người giao hàng trong session
        /// </summary>
        private const string SHIPPER_SEARCH = "ShipperSearchInput";

        /// <summary>
        /// Trang chủ: Hiển thị form tìm kiếm và thiết lập session mặc định
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH);

            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                };
            }

            ApplicationContext.SetSessionData(SHIPPER_SEARCH, input);
            return View(input);
        }

        /// <summary>
        /// Thực hiện tìm kiếm (AJAX) và trả về PartialView bảng dữ liệu
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListShippersAsync(input);
            ApplicationContext.SetSessionData(SHIPPER_SEARCH, input);

            return PartialView("Search", result);
        }

        /// <summary>
        /// Form bổ sung người giao hàng mới
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";
            var model = new Shipper()
            {
                ShipperID = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Form cập nhật thông tin người giao hàng
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu (Thêm mới hoặc Cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Shipper data)
        {
            try
            {
                // 1. Kiểm tra dữ liệu bắt buộc
                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Tên người giao hàng không được để trống");

                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

                if (!ModelState.IsValid)
                {
                    ViewBag.Title = data.ShipperID == 0 ? "Bổ sung người giao hàng" : "Cập nhật thông tin";
                    return View("Edit", data);
                }

                // 2. Thực hiện lưu vào Database
                if (data.ShipperID == 0)
                    await PartnerDataService.AddShipperAsync(data);
                else
                    await PartnerDataService.UpdateShipperAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại sau.");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xác nhận xóa hoặc thực hiện xóa người giao hàng
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await PartnerDataService.DeleteShipperAsync(id);
                if (!result)
                {
                    TempData["ErrorMessage"] = "Không thể xóa người giao hàng này (do có dữ liệu liên quan)";
                }
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }
    }
}