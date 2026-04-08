using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.HR; // Thay đổi namespace phù hợp với nơi bạn chứa class Employee

namespace SV22T1020657.DataLayers.SQLServer
{
    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly string _connectionString;

        public EmployeeRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Employee data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Employees (FullName, BirthDate, Address, Phone, Email, Password, Photo, IsWorking, RoleNames)
                VALUES (@FullName, @BirthDate, @Address, @Phone, @Email, @Password, @Photo, @IsWorking, @RoleNames);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Employees WHERE EmployeeID = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Employees WHERE EmployeeID = @id";
            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            var searchPattern = $"%{input.SearchValue}%";

            string countSql = "SELECT COUNT(*) FROM Employees WHERE (@SearchValue = N'') OR (FullName LIKE @SearchValue)";
            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, new { SearchValue = searchPattern });

            string dataSql = @"
                SELECT * FROM Employees 
                WHERE (@SearchValue = N'') OR (FullName LIKE @SearchValue)
                ORDER BY FullName";

            if (input.PageSize > 0)
                dataSql += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var dataItems = await connection.QueryAsync<Employee>(dataSql, new { SearchValue = searchPattern, Offset = input.Offset, PageSize = input.PageSize });

            return new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Employees
                SET FullName = @FullName, BirthDate = @BirthDate, Address = @Address, Phone = @Phone,
                    Email = @Email, Password = @Password, Photo = @Photo, IsWorking = @IsWorking, RoleNames = @RoleNames
                WHERE EmployeeID = @EmployeeID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT CASE WHEN EXISTS(
                    SELECT 1 FROM Employees WHERE Email = @Email AND EmployeeID <> @id
                ) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, id = id });
        }
    }
}