using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Catalog;
using SV22T1020657.Models.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020657.DataLayers.SQLServer
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Products (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                VALUES (@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                
                string sql = @"
            DELETE FROM ProductPhotos WHERE ProductID = @productID;
            DELETE FROM ProductAttributes WHERE ProductID = @productID;
            DELETE FROM Products WHERE ProductID = @productID;
        ";

                var result = await connection.ExecuteAsync(sql, new { productID });
                return result > 0;
            }
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT * FROM Products WHERE ProductID = @productID";
            return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "SELECT CASE WHEN EXISTS(SELECT 1 FROM OrderDetails WHERE ProductID = @productID) THEN 1 ELSE 0 END";
            return await connection.ExecuteScalarAsync<bool>(sql, new { productID });
        }

        /// <summary>
        /// Hàm ListAsync Hoàn Chỉnh: Thêm lọc theo Loại, Nhà cung cấp và Giá
        /// </summary>
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            var searchPattern = string.IsNullOrEmpty(input.SearchValue) ? "%%" : $"%{input.SearchValue}%";

            string filterCondition = @"
                (@SearchValue = N'' OR ProductName LIKE @SearchValue)
                AND (@CategoryID = 0 OR CategoryID = @CategoryID)
                AND (@SupplierID = 0 OR SupplierID = @SupplierID)
                AND (@MinPrice <= 0 OR Price >= @MinPrice)
                AND (@MaxPrice <= 0 OR Price <= @MaxPrice)";

            // Tham số truyền vào Dapper
            var parameters = new
            {
                SearchValue = searchPattern,
                CategoryID = input.CategoryID,
                SupplierID = input.SupplierID,
                MinPrice = input.MinPrice,
                MaxPrice = input.MaxPrice,
                Offset = (input.Page - 1) * input.PageSize,
                PageSize = input.PageSize
            };

            // 1. Đếm tổng số dòng
            string countSql = $"SELECT COUNT(*) FROM Products WHERE {filterCondition}";
            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

            // 2. Truy vấn lấy dữ liệu phân trang
            string dataSql = $"SELECT * FROM Products WHERE {filterCondition} ORDER BY ProductName";
            if (input.PageSize > 0)
                dataSql += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var dataItems = await connection.QueryAsync<Product>(dataSql, parameters);

            return new PagedResult<Product>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"UPDATE Products 
               SET ProductName = @ProductName,
                   CategoryID = @CategoryID, 
                   SupplierID = @SupplierID, 
                   Unit = @Unit,
                   Price = @Price,
                   Photo = @Photo,
                   IsSelling = @IsSelling
               WHERE ProductID = @ProductID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }


        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductAttributes (ProductID, AttributeName, AttributeValue, DisplayOrder)
                           VALUES (@ProductID, @AttributeName, @AttributeValue, @DisplayOrder); SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.ExecuteAsync("DELETE FROM ProductAttributes WHERE AttributeID = @attributeID", new { attributeID }) > 0;
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>("SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID", new { attributeID });
        }

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            var list = await connection.QueryAsync<ProductAttribute>("SELECT * FROM ProductAttributes WHERE ProductID = @productID ORDER BY DisplayOrder", new { productID });
            return list.ToList();
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE ProductAttributes SET AttributeName = @AttributeName, AttributeValue = @AttributeValue, DisplayOrder = @DisplayOrder WHERE AttributeID = @AttributeID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        // --- 3. XỬ LÝ ẢNH (PHOTOS) - GIỮ NGUYÊN ---

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductPhotos (ProductID, Photo, Description, DisplayOrder, IsHidden)
                           VALUES (@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden); SELECT SCOPE_IDENTITY();";
            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.ExecuteAsync("DELETE FROM ProductPhotos WHERE PhotoID = @photoID", new { photoID }) > 0;
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>("SELECT * FROM ProductPhotos WHERE PhotoID = @photoID", new { photoID });
        }

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            var list = await connection.QueryAsync<ProductPhoto>("SELECT * FROM ProductPhotos WHERE ProductID = @productID ORDER BY DisplayOrder", new { productID });
            return list.ToList();
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE ProductPhotos SET Photo = @Photo, Description = @Description, DisplayOrder = @DisplayOrder, IsHidden = @IsHidden WHERE PhotoID = @PhotoID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }
    }
}