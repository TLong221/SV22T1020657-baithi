using SV22T1020657.Models.Sales;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SV22T1020657.Models.Entities
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }
        public DateTime OrderTime { get; set; }
        [Required]
        public string CustomerAddress { get; set; } = string.Empty;
        [Required]
        public string CustomerPhone { get; set; } = string.Empty;

        /// <summary>
        /// Trạng thái đơn hàng:
        /// 1: Chờ xác nhận
        /// 2: Đang xử lý
        /// 3: Đang giao hàng
        /// 4: Hoàn thành
        /// -1: Đã hủy
        /// </summary>
        public int Status { get; set; }
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}