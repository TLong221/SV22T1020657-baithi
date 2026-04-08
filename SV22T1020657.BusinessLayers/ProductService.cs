using Microsoft.Data.SqlClient;
using Dapper;
using ProductEntity = SV22T1020657.Models.Entities.Product;
using SV22T1020657.Models.Catalog; 
using System.Data;

namespace SV22T1020657.BusinessLayers
{
    public static class ProductService 
    {
        private static readonly string _connectionString = Configuration.ConnectionString;


        public static List<Product> ListProducts(int page, int pageSize, string searchValue, decimal minPrice, decimal maxPrice, int categoryID = 0)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                int offset = (page - 1) * pageSize;
                string sql = @"SELECT p.* 
                               FROM Products p
                               LEFT JOIN Categories c ON p.CategoryID = c.CategoryID
                               WHERE (@SearchValue = N'' 
                                      OR p.ProductName LIKE N'%' + @SearchValue + '%' 
                                      OR c.CategoryName LIKE N'%' + @SearchValue + '%')
                                 AND (p.Price >= @MinPrice)
                                 AND (@MaxPrice <= 0 OR p.Price <= @MaxPrice) 
                                 AND (@CategoryID = 0 OR p.CategoryID = @CategoryID)
                               ORDER BY p.ProductID DESC
                               OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

                return connection.Query<Product>(sql, new
                {
                    SearchValue = searchValue ?? "",
                    MinPrice = minPrice,
                    MaxPrice = maxPrice,
                    CategoryID = categoryID,
                    Offset = offset,
                    PageSize = pageSize
                }).ToList();
            }
        }

        public static Product? GetProduct(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM Products WHERE ProductId = @ProductId";
                return connection.QueryFirstOrDefault<Product>(sql, new { ProductId = id });
            }
        }

        // --- BỔ SUNG: QUẢN LÝ THƯ VIỆN ẢNH ---

        public static List<ProductPhoto> ListPhotos(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductPhotos WHERE ProductID = @ProductID ORDER BY DisplayOrder ASC";
                return connection.Query<ProductPhoto>(sql, new { ProductID = productID }).ToList();
            }
        }

        public static ProductPhoto? GetPhoto(long photoID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductPhotos WHERE PhotoID = @PhotoID";
                return connection.QueryFirstOrDefault<ProductPhoto>(sql, new { PhotoID = photoID });
            }
        }

      

        public static List<ProductAttribute> ListAttributes(int productID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductAttributes WHERE ProductID = @ProductID ORDER BY DisplayOrder ASC";
                return connection.Query<ProductAttribute>(sql, new { ProductID = productID }).ToList();
            }
        }

        public static ProductAttribute? GetAttribute(long attributeID)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                string sql = "SELECT * FROM ProductAttributes WHERE AttributeID = @AttributeID";
                return connection.QueryFirstOrDefault<ProductAttribute>(sql, new { AttributeID = attributeID });
            }
        }
    }
}