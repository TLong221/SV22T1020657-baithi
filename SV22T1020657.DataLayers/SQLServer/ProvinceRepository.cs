using Dapper;
using Microsoft.Data.SqlClient; // Hoặc System.Data.SqlClient tùy phiên bản .NET bạn dùng
using SV22T1020657.DataLayers.Interfaces; // Tùy thuộc vào nơi bạn đặt IDataDictionaryRepository
using SV22T1020657.Models.Common; // Tùy thuộc vào nơi bạn đặt class Province
using SV22T1020657.Models.DataDictionary;
using System.Collections.Generic;
using System.Linq;

namespace SV22T1020657.DataLayers.SQLServer
{
    /// <summary>
    /// Thực thi các phép toán trên bảng Provinces (Tỉnh/Thành)
    /// </summary>
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor truyền vào chuỗi kết nối
        /// </summary>
        /// <param name="connectionString"></param>
        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách các tỉnh/thành phố
        /// </summary>
        /// <returns></returns>
        public List<Province> List()
        {
            using var connection = new SqlConnection(_connectionString);
            // Cú pháp Dapper thực thi SQL và tự động map vào List<Province>
            // Sắp xếp theo tên tỉnh thành để dễ tìm kiếm trên giao diện
            var sql = "SELECT * FROM Provinces ORDER BY ProvinceName";

            return connection.Query<Province>(sql).ToList();
        }

        public async Task<List<Province>> ListAsync()
        {
            using var connection = new SqlConnection(_connectionString);

            var sql = "SELECT * FROM Provinces ORDER BY ProvinceName";

            var data = await connection.QueryAsync<Province>(sql);

            return data.ToList();
        }

        // --- LƯU Ý ---
        // Nếu Interface IDataDictionaryRepository<T> của bạn có định nghĩa thêm các hàm khác
        // như Add(), Update(), Delete(), Get() hay Search(), hệ thống sẽ báo gạch chân đỏ ở tên class.
        // Bạn chỉ cần đưa chuột vào tên class ProvinceRepository -> nhấn Ctrl + . -> chọn "Implement interface"
        // để Visual Studio tự động sinh ra các hàm còn thiếu nhé!
    }
}