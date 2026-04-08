using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.DataLayers.SQLServer;
using SV22T1020657.Models.Catalog;
using SV22T1020657.Models.Common;

namespace SV22T1020657.BusinessLayers
{

    /// <summary>
    /// lớp lưu giữ các thông tin cấu hình sử dụng trong Business Layer
    /// </summary>
    public static class Configuration
    {
        private static string _connectionString = "";
        /// <summary>
        /// hàm có chức năng khởi tạo cấu hình cho Business Layer
        /// (hàm này phải dc gọi trước khi chạy ứng dụng)
        /// </summary>
        /// <param name="]connectionString"></param>
        
        public static void Initialize(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy chuỗi tham số kết nối đến csdl
        /// </summary>
        
        public static string ConnectionString => _connectionString;


    }
}
