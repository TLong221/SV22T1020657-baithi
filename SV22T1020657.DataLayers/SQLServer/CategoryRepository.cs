using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Catalog;
using SV22T1020657.Models.Common;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020657.DataLayers.SQLServer
{
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string _connectionString;

        public CategoryRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách danh mục và số lượng sản phẩm 
        /// </summary>
        public async Task<IEnumerable<CategoryWithCount>> ListCategoriesWithCountAsync()
        {
            using (var connection = new SqlConnection(_connectionString))
            {

                await connection.OpenAsync();

                string sql = @"
            SELECT c.CategoryID AS CategoryID, 
                   c.CategoryName AS CategoryName, 
                   COUNT(p.ProductID) AS ProductCount
            FROM Categories AS c
            LEFT JOIN Products AS p ON c.CategoryID = p.CategoryID
            GROUP BY c.CategoryID, c.CategoryName
            ORDER BY c.CategoryName";


                var result = await connection.QueryAsync<CategoryWithCount>(sql);

                return result.ToList();
            }
        }



        public async Task<int> AddAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO Categories (CategoryName, Description)
                           VALUES (@CategoryName, @Description);
                           SELECT CAST(SCOPE_IDENTITY() as int);";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM Categories WHERE CategoryID = @id";
            return await connection.ExecuteAsync(sql, new { id }) > 0;
        }

        public async Task<Category?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Categories WHERE CategoryID = @id";
            return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM Products WHERE CategoryID = @id) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { id });
        }

        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            var parameters = new
            {
                SearchValue = $"%{input.SearchValue}%",
                Offset = input.Offset,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(*) FROM Categories 
                                WHERE (@SearchValue = N'%%') OR (CategoryName LIKE @SearchValue)";
            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

            string dataSql = @"SELECT * FROM Categories 
                               WHERE (@SearchValue = N'%%') OR (CategoryName LIKE @SearchValue)
                               ORDER BY CategoryName";

            if (input.PageSize > 0)
            {
                dataSql += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            }

            var dataItems = await connection.QueryAsync<Category>(dataSql, parameters);

            return new PagedResult<Category>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        public async Task<bool> UpdateAsync(Category data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"UPDATE Categories
                           SET CategoryName = @CategoryName,
                               Description = @Description
                           WHERE CategoryID = @CategoryID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }
    }
}