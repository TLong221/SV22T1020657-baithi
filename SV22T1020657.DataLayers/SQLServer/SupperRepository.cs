using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Partner;


namespace SV22T1020657.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho nhà cung cấp (Supplier) trên SQL Server
    /// </summary>
    public class SupplierRepository : IGenericRepository<Supplier>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public SupplierRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Bổ sung một nhà cung cấp mới vào CSDL
        /// </summary>
        /// <param name="data">Dữ liệu nhà cung cấp cần bổ sung</param>
        /// <returns>Mã của nhà cung cấp vừa được bổ sung</returns>
        public async Task<int> AddAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Suppliers (SupplierName, ContactName, Province, Address, Phone, Email)
                VALUES (@SupplierName, @ContactName, @Province, @Address, @Phone, @Email);
                SELECT SCOPE_IDENTITY();";

            var result = await connection.ExecuteScalarAsync<int>(sql, data);
            return result;
        }

        /// <summary>
        /// Xóa một nhà cung cấp theo mã id
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Suppliers WHERE SupplierID = @id";

            var result = await connection.ExecuteAsync(sql, new { id });
            return result > 0;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một nhà cung cấp theo id
        /// </summary>
        /// <param name="id">Mã nhà cung cấp</param>
        /// <returns>Đối tượng Supplier hoặc null nếu không tìm thấy</returns>
        public async Task<Supplier?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Suppliers WHERE SupplierID = @id";

            var result = await connection.QueryFirstOrDefaultAsync<Supplier>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Kiểm tra xem nhà cung cấp có dữ liệu liên quan (trong bảng Products) hay không
        /// </summary>
        /// <param name="id">Mã nhà cung cấp</param>
        /// <returns>True nếu đã được sử dụng, ngược lại False</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Products WHERE SupplierID = @id) THEN 1 ELSE 0 END";

            var result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn và tìm kiếm nhà cung cấp có phân trang
        /// </summary>
        /// <param name="input">Điều kiện tìm kiếm và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách nhà cung cấp</returns>
        public async Task<PagedResult<Supplier>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            var searchPattern = $"%{input.SearchValue}%";

            // 1. Đếm tổng số dòng dữ liệu thỏa mãn điều kiện
            string countSql = @"
                SELECT COUNT(*) FROM Suppliers 
                WHERE (@SearchValue = N'') OR (SupplierName LIKE @SearchValue OR ContactName LIKE @SearchValue)";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { SearchValue = searchPattern });

            // 2. Lấy dữ liệu phân trang
            string dataSql = @"
                SELECT * FROM Suppliers 
                WHERE (@SearchValue = N'') OR (SupplierName LIKE @SearchValue OR ContactName LIKE @SearchValue)
                ORDER BY SupplierName";

            // Nếu có phân trang thì thêm OFFSET và FETCH NEXT
            if (input.PageSize > 0)
            {
                dataSql += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            }

            var dataItems = await connection.QueryAsync<Supplier>(dataSql, new
            {
                SearchValue = searchPattern,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Supplier>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một nhà cung cấp
        /// </summary>
        /// <param name="data">Dữ liệu nhà cung cấp cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Supplier data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Suppliers
                SET SupplierName = @SupplierName,
                    ContactName = @ContactName,
                    Province = @Province,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email
                WHERE SupplierID = @SupplierID";

            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }
    }
}