using SV22T1020657.Models.Common;
using System;

namespace SV22T1020657.Models.Catalog
{
    /// <summary>
    /// Biểu diễn dữ liệu đầu vào tìm kiếm, phân trang đối với mặt hàng
    /// </summary>
    public class ProductSearchInput : PaginationSearchInput
    {
        /// <summary>
        /// Mã loại hàng
        /// </summary>
        public int CategoryID { get; set; } = 0;

        /// <summary>
        /// Mã nhà cung cấp
        /// </summary>
        public int SupplierID { get; set; } = 0;

        /// <summary>
        /// Giá tối thiểu - Đổi thành decimal để khớp với SQL và Repository
        /// </summary>
        public decimal MinPrice { get; set; } = 0;

        /// <summary>
        /// Mức giá tối đa
        /// </summary>
        public decimal MaxPrice { get; set; } = 0;

        public decimal minPrice { get => MinPrice; set => MinPrice = value; }
        public decimal maxPrice { get => MaxPrice; set => MaxPrice = value; }
    }
}