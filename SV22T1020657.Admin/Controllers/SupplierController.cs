using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020657.Admin.AppCodes;
using SV22T1020657.BusinessLayers;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Partner;

namespace SV22T1020657.Admin.Controllers
{
    [Authorize]
    public class SupplierController : Controller
    {
        /// <summary>
        /// Tên của biến dùng để lưu điều kiện tìm kiếm Nhà cung cấp trong session
        /// </summary>
        private const string SUPPLIER_SEARCH = "SupplierSearchInput";

        /// <summary>
        /// Trang danh sách nhà cung cấp (chứa form tìm kiếm)
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SUPPLIER_SEARCH);

            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                };
            }

            ApplicationContext.SetSessionData(SUPPLIER_SEARCH, input);
            return View(input);
        }

        /// <summary>
        /// Thực hiện tìm kiếm và trả về bảng kết quả (PartialView)
        /// </summary>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListSuppliersAsync(input);
            ApplicationContext.SetSessionData(SUPPLIER_SEARCH, input);

            return PartialView("Search", result);
        }

        /// <summary>
        /// Giao diện thêm mới nhà cung cấp
        /// </summary>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhà cung cấp";
            var model = new Supplier()
            {
                SupplierID = 0,
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Giao diện cập nhật thông tin nhà cung cấp
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhà cung cấp";

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu nhà cung cấp (Thêm mới hoặc Cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            try
            {
                ViewBag.Title = data.SupplierID == 0 ? "Bổ sung nhà cung cấp" : "Cập nhật thông tin nhà cung cấp";

                // 1. Kiểm tra dữ liệu đầu vào
                if (string.IsNullOrWhiteSpace(data.SupplierName))
                    ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên nhà cung cấp");

                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

                if (string.IsNullOrEmpty(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // 2. Hiệu chỉnh dữ liệu
                if (string.IsNullOrWhiteSpace(data.ContactName)) data.ContactName = data.SupplierName;
                data.Phone = data.Phone ?? "";
                data.Address = data.Address ?? "";
                data.Email = data.Email ?? "";

                // 3. Thực hiện lưu
                if (data.SupplierID == 0)
                {
                    await PartnerDataService.AddSupplierAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateSupplierAsync(data);
                }

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa nhà cung cấp
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await PartnerDataService.DeleteSupplierAsync(id);
                if (!result)
                {
                    TempData["ErrorMessage"] = "Không thể xóa nhà cung cấp này (do có dữ liệu liên quan)";
                }
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }
    }
}