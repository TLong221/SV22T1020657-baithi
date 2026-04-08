using Microsoft.AspNetCore.Mvc;
using SV22T1020657.Admin;
using SV22T1020657.Admin.AppCodes;
using SV22T1020657.Admin.Sales;
using SV22T1020657.BusinessLayers;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Catalog;
using SV22T1020657.Models.Sales;
using System.Globalization;

namespace SV22T1020657.Admin.Controllers
{
    //[Authorize(Roles = "Sales")]
    public class OrderController : Controller
    {
        private const string PRODUCT_SEARCH = "SearchProductToSale";
        private const string ORDER_SEARCH = "OrderSearchInput";
        private readonly IOrderRepository orderRepository;

        public OrderController(IOrderRepository orderRepository)
        {
            this.orderRepository = orderRepository;
        }

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0,
                    TimeRange = ""
                };
            }
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm đơn hàng với xử lý khoảng thời gian chính xác
        /// </summary>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input == null)
            {
                input = new OrderSearchInput { Page = 1, PageSize = ApplicationContext.PageSize, SearchValue = "", Status = 0, TimeRange = "" };
            }

            // Xử lý TimeRange
            if (!string.IsNullOrEmpty(input.TimeRange))
            {
                // Tách chuỗi theo dấu gạch ngang (chú ý có thể là dấu gạch ngang ngắn hoặc dài)
                string[] dates = input.TimeRange.Split(new string[] { " - " }, StringSplitOptions.RemoveEmptyEntries);

                if (dates.Length == 2)
                {
                    if (DateTime.TryParseExact(dates[0].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime df))
                        input.DateFrom = df;

                    if (DateTime.TryParseExact(dates[1].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                        input.DateTo = dt.AddDays(1).AddTicks(-1);
                }
                else
                {
                    // Trường hợp chỉ có 1 ngày (như trong ảnh bạn gửi)
                    if (DateTime.TryParseExact(input.TimeRange.Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
                    {
                        input.DateFrom = d;
                        input.DateTo = d.AddDays(1).AddTicks(-1);
                    }
                }
            }

            var model = await orderRepository.ListAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return View(model);
        }

        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
                input = new ProductSearchInput() { Page = 1, PageSize = 10 }; // Tăng PageSize để dễ chọn hàng
            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }
        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            // 1. Kiểm tra đăng nhập
            var userData = User.GetUserData();
            if (userData == null)
                return Json(new ApiResult(0, "Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại."));

            // 2. Kiểm tra dữ liệu đầu vào
            if (customerID <= 0) return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));
            if (string.IsNullOrWhiteSpace(province)) return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành"));
            if (string.IsNullOrWhiteSpace(address)) return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            // 3. Lấy giỏ hàng
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0) return Json(new ApiResult(0, "Giỏ hàng đang trống, vui lòng chọn mặt hàng cần bán"));

            // 4. Khởi tạo đối tượng đơn hàng
            var order = new Order()
            {
                CustomerID = customerID,
                DeliveryAddress = address,
                DeliveryProvince = province,
                EmployeeID = int.Parse(userData.UserId),
                OrderTime = DateTime.Now,
                Status = OrderStatusEnum.New
            };

            // 5. Chuyển đổi giỏ hàng sang chi tiết đơn hàng
            var orderDetails = cart.Select(item => new OrderDetail()
            {
                ProductID = item.ProductID,
                Quantity = item.Quantity,
                SalePrice = item.SalePrice
            }).ToList();

            // 6. Lưu vào Database thông qua Business Layer
            try
            {
                int orderID = await SalesDataService.AddOrderAsync(order, orderDetails);
                ShoppingCartService.ClearCart(); // Xóa giỏ hàng sau khi lập đơn thành công
                return Json(new ApiResult(orderID)); // Trả về ID đơn hàng mới để chuyển trang
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, "Lỗi hệ thống khi lưu đơn hàng: " + ex.Message));
            }
        }

        /// <summary>
        /// Hiển thị chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Details(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null) return RedirectToAction("Index");

            var details = await SalesDataService.ListOrderDetailsAsync(id);
            var model = new OrderDetailModel()
            {
                Order = order,
                Details = details
            };
            return View("Details", model);
        }

       
        

        public async Task<IActionResult> Accept(int id)
        {
            int employeeID = int.Parse(User.GetUserData().UserId);
            bool result = await SalesDataService.AcceptOrderAsync(id, employeeID);
            if (!result)
                TempData["Message"] = "Không thể duyệt đơn hàng này";
            return RedirectToAction("Details", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Shipping(int id)
        {
            return PartialView(id);
        }

        // 2. CHỈ GIỮ LẠI MỘT HÀM POST (Để xử lý dữ liệu gửi lên)
        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            if (shipperID <= 0)
            {
                TempData["Message"] = "Vui lòng chọn người giao hàng";
                return RedirectToAction("Details", new { id = id });
            }

            bool result = await SalesDataService.ShipOrderAsync(id, shipperID);
            if (result)
            {
                return RedirectToAction("Details", new { id = id });
            }
            else
            {
                TempData["Message"] = "Không thể ghi nhận chuyển hàng. Vui lòng kiểm tra lại trạng thái đơn hàng.";
                return RedirectToAction("Details", new { id = id });
            }
        }

        public async Task<IActionResult> Finish(int id)
        {
            bool result = await SalesDataService.FinishOrderAsync(id);
            if (!result) TempData["Message"] = "Không thể ghi nhận hoàn tất";
            return RedirectToAction("Details", new { id });
        }

        public async Task<IActionResult> Reject(int id)
        {
            int employeeID = int.Parse(User.GetUserData().UserId);
            bool result = await SalesDataService.RejectOrderAsync(id, employeeID);
            if (!result) TempData["Message"] = "Không thể từ chối đơn hàng";
            return RedirectToAction("Details", new { id });
        }

        public async Task<IActionResult> Cancel(int id)
        {
            bool result = await SalesDataService.CancelOrderAsync(id);
            if (!result) TempData["Message"] = "Không thể hủy đơn hàng";
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            bool result = await SalesDataService.DeleteOrderAsync(id);
            return Json(result ? new ApiResult(1) : new ApiResult(0, "Xóa thất bại (Chỉ xóa đơn hàng đã Hủy/Từ chối)"));
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null || !product.IsSelling) return Json(new ApiResult(0, "Mặt hàng không hợp lệ"));

            ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
            {
                ProductID = productID,
                Quantity = quantity,
                SalePrice = price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            });
            return Json(new ApiResult(1));
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1));
        }

        public IActionResult DeleteCartItem(int productId)
        {
            var cart = ShoppingCartService.GetShoppingCart();
            var item = cart.FirstOrDefault(m => m.ProductID == productId);
            if (item != null)
            {
                ShoppingCartService.RemoveCartItem(productId);
                return Json(new { success = true });
            }
            return Json(new { success = false, message = "Không tìm thấy sản phẩm" });
        }

        
        [HttpPost]
        public IActionResult ClearCart()
        {
            ShoppingCartService.ClearCart();
            return Json(new { success = true });
        }
    }
}