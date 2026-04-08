using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.DataLayers.SQLServer;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Sales;

namespace SV22T1020657.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xử lý dữ liệu liên quan đến bán hàng
    /// bao gồm: đơn hàng (Order) và chi tiết đơn hàng (OrderDetail).
    /// </summary>
    public static class SalesDataService
    {
        private static readonly IOrderRepository orderDB;

        /// <summary>
        /// Constructor
        /// </summary>
        static SalesDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        #region Order

        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng dưới dạng phân trang
        /// </summary>
        public static async Task<PagedResult<OrderViewInfo>> ListOrdersAsync(OrderSearchInput input)
        {
            return await orderDB.ListAsync(input);
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một đơn hàng
        /// </summary>
        public static async Task<OrderViewInfo?> GetOrderAsync(int orderID)
        {
            return await orderDB.GetAsync(orderID);
        }

        /// <summary>
        /// Tạo đơn hàng mới (Chỉ thông tin chung)
        /// </summary>
        public static async Task<int> AddOrderAsync(Order data)
        {
            data.Status = OrderStatusEnum.New;
            data.OrderTime = DateTime.Now;
            return await orderDB.AddAsync(data);
        }

        /// <summary>
        /// Tạo đơn hàng mới kèm theo danh sách chi tiết đơn hàng (Sử dụng Transaction)
        /// </summary>
        public static async Task<int> AddOrderAsync(Order data, List<OrderDetail> details)
        {
            // Kiểm tra tránh lỗi: Nếu 'data' được truyền vào từ một Model bọc (như OrderModel)
            // thì phải đảm bảo ta đang dùng đúng đối tượng Order. 
            // Ở đây tham số 'data' đã là kiểu Order nên ta dùng trực tiếp.
            data.Status = OrderStatusEnum.New;
            data.OrderTime = DateTime.Now;

            return await orderDB.AddAsync(data, details);
        }

        /// <summary>
        /// Cập nhật thông tin đơn hàng
        /// </summary>
        public static async Task<bool> UpdateOrderAsync(Order data)
        {
            return await orderDB.UpdateAsync(data);
        }

        /// <summary>
        /// Xóa đơn hàng (Chỉ nên xóa khi ở trạng thái Mới, Từ chối hoặc Hủy)
        /// </summary>
        public static async Task<bool> DeleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null) return false;

            if (order.Status == OrderStatusEnum.New ||
                order.Status == OrderStatusEnum.Rejected ||
                order.Status == OrderStatusEnum.Cancelled)
            {
                return await orderDB.DeleteAsync(orderID);
            }
            return false;
        }

        #endregion

        #region Order Status Processing

        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New) return false;

            order.EmployeeID = employeeID;
            order.AcceptTime = DateTime.Now;
            order.Status = OrderStatusEnum.Accepted;

            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New) return false;

            order.EmployeeID = employeeID;
            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Rejected;

            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> CancelOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null) return false;

            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                return false;

            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Cancelled;

            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Accepted) return false;

            order.ShipperID = shipperID;
            order.ShippedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Shipping;

            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> CompleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Shipping) return false;

            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Completed;

            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> FinishOrderAsync(int orderID) => await CompleteOrderAsync(orderID);

        #endregion

        #region Order Detail

        public static async Task<List<OrderDetailViewInfo>> ListOrderDetailsAsync(int orderID)
        {
            return await orderDB.ListDetailsAsync(orderID);
        }

        public static async Task<OrderDetailViewInfo?> GetOrderDetailAsync(int orderID, int productID)
        {
            return await orderDB.GetDetailAsync(orderID, productID);
        }

        public static async Task<bool> AddOrderDetailAsync(OrderDetail data)
        {
            // LƯU Ý: Không gọi data.Order hay data.Details ở đây vì 'data' chính là 1 dòng chi tiết
            return await orderDB.AddDetailAsync(data);
        }

        public static async Task<bool> UpdateOrderDetailAsync(OrderDetail data)
        {
            return await orderDB.UpdateDetailAsync(data);
        }

        public static async Task<bool> DeleteOrderDetailAsync(int orderID, int productID)
        {
            return await orderDB.DeleteDetailAsync(orderID, productID);
        }

        // --- Aliases ---
        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID) => await ListOrderDetailsAsync(orderID);
        public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID) => await GetOrderDetailAsync(orderID, productID);
        public static async Task<bool> AddDetailAsync(OrderDetail data) => await AddOrderDetailAsync(data);
        public static async Task<bool> UpdateDetailAsync(OrderDetail data) => await UpdateOrderDetailAsync(data);
        public static async Task<bool> DeleteDetailAsync(int orderID, int productID) => await DeleteOrderDetailAsync(orderID, productID);

        #endregion
    }
}