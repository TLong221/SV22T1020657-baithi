using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Partner;


namespace SV22T1020657.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các phép xử lý dữ liệu cho khách hàng (Customer) trên SQL Server
    /// </summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor khởi tạo repository với chuỗi kết nối
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến CSDL SQL Server</param>
        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Bổ sung một khách hàng mới vào CSDL
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng cần bổ sung</param>
        /// <returns>Mã của khách hàng vừa được bổ sung</returns>
        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Customers (CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
                VALUES (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);
                SELECT SCOPE_IDENTITY();";

            var result = await connection.ExecuteScalarAsync<int>(sql, data);
            return result;
        }

        /// <summary>
        /// Xóa một khách hàng theo mã id
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>True nếu xóa thành công, ngược lại False</returns>
        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Customers WHERE CustomerID = @id";

            var result = await connection.ExecuteAsync(sql, new { id });
            return result > 0;
        }

        /// <summary>
        /// Lấy thông tin chi tiết của một khách hàng theo id
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>Đối tượng Customer hoặc null nếu không tìm thấy</returns>
        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Customers WHERE CustomerID = @id";

            var result = await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Kiểm tra xem khách hàng có dữ liệu liên quan (trong bảng Orders) hay không
        /// </summary>
        /// <param name="id">Mã khách hàng</param>
        /// <returns>True nếu đã được sử dụng, ngược lại False</returns>
        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE CustomerID = @id) THEN 1 ELSE 0 END";

            var result = await connection.ExecuteScalarAsync<bool>(sql, new { id });
            return result;
        }

        /// <summary>
        /// Truy vấn và tìm kiếm khách hàng có phân trang
        /// </summary>
        /// <param name="input">Điều kiện tìm kiếm và phân trang</param>
        /// <returns>Kết quả phân trang chứa danh sách khách hàng</returns>
        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            var searchPattern = $"%{input.SearchValue}%";

            // Đếm tổng số dòng
            string countSql = @"
                SELECT COUNT(*) FROM Customers 
                WHERE (@SearchValue = N'') OR (CustomerName LIKE @SearchValue OR ContactName LIKE @SearchValue)";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { SearchValue = searchPattern });

            // Lấy dữ liệu
            string dataSql = @"
                SELECT * FROM Customers 
                WHERE (@SearchValue = N'') OR (CustomerName LIKE @SearchValue OR ContactName LIKE @SearchValue)
                ORDER BY CustomerName";

            if (input.PageSize > 0)
            {
                dataSql += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            }

            var dataItems = await connection.QueryAsync<Customer>(dataSql, new
            {
                SearchValue = searchPattern,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            return new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        /// <summary>
        /// Cập nhật thông tin của một khách hàng
        /// </summary>
        /// <param name="data">Dữ liệu khách hàng cần cập nhật</param>
        /// <returns>True nếu cập nhật thành công, ngược lại False</returns>
        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Customers
                SET CustomerName = @CustomerName,
                    ContactName = @ContactName,
                    Province = @Province,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    IsLocked = @IsLocked
                WHERE CustomerID = @CustomerID";

            var result = await connection.ExecuteAsync(sql, data);
            return result > 0;
        }

        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không (đã tồn tại chưa)
        /// </summary>
        /// <param name="email">Email cần kiểm tra</param>
        /// <param name="id">Mã khách hàng đang được kiểm tra (0 nếu là thêm mới)</param>
        /// <returns>True nếu email ĐÃ TỒN TẠI ở người khác, ngược lại False</returns>
        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            // Kiểm tra xem có bất kỳ dòng nào có cùng Email nhưng khác CustomerID hiện tại không
            string sql = @"
                SELECT CASE WHEN EXISTS(
                    SELECT 1 FROM Customers WHERE Email = @Email AND CustomerID <> @id
                ) THEN 1 ELSE 0 END";

            var result = await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, id = id });
            return result;
        }
    }
}