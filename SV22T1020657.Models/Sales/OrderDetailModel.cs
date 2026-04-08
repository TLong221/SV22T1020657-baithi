namespace SV22T1020657.Models.Sales
{
    /// <summary>
    /// ViewModel dùng để hiển thị toàn bộ thông tin đơn hàng và danh sách mặt hàng
    /// </summary>
    public class OrderDetailModel
    {
        public OrderViewInfo? Order { get; set; }        
        public List<OrderDetailViewInfo> Details { get; set; } = new List<OrderDetailViewInfo>(); 
    }
}