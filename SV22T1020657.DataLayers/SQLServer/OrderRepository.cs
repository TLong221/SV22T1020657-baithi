using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Sales;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020657.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                INSERT INTO Orders (CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, EmployeeID, Status)
                VALUES (@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, @EmployeeID, @Status);
                SELECT CAST(SCOPE_IDENTITY() as int);";
            return await connection.ExecuteScalarAsync<int>(sql, new
            {
                data.CustomerID,
                data.OrderTime,
                data.DeliveryProvince,
                data.DeliveryAddress,
                data.EmployeeID,
                Status = (int)data.Status
            });
        }

        public async Task<int> AddAsync(Order data, IEnumerable<OrderDetail> details)
        {
            int orderID = 0;
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string sqlOrder = @"
                            INSERT INTO Orders (CustomerID, OrderTime, DeliveryProvince, DeliveryAddress, EmployeeID, Status)
                            VALUES (@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress, @EmployeeID, @Status);
                            SELECT CAST(SCOPE_IDENTITY() as int);";

                        orderID = await connection.ExecuteScalarAsync<int>(sqlOrder, new
                        {
                            data.CustomerID,
                            data.OrderTime,
                            data.DeliveryProvince,
                            data.DeliveryAddress,
                            data.EmployeeID,
                            Status = (int)data.Status
                        }, transaction);

                        string sqlDetail = @"
                            INSERT INTO OrderDetails (OrderID, ProductID, Quantity, SalePrice)
                            VALUES (@OrderID, @ProductID, @Quantity, @SalePrice)";

                        foreach (var item in details)
                        {
                            await connection.ExecuteAsync(sqlDetail, new
                            {
                                OrderID = orderID,
                                item.ProductID,
                                item.Quantity,
                                item.SalePrice
                            }, transaction);
                        }

                        await transaction.CommitAsync();
                    }
                    catch
                    {
                        await transaction.RollbackAsync();
                        orderID = 0;
                    }
                }
                await connection.CloseAsync();
            }
            return orderID;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.ExecuteAsync("DELETE FROM OrderDetails WHERE OrderID = @orderID", new { orderID });
            string sql = "DELETE FROM Orders WHERE OrderID = @orderID";
            return await connection.ExecuteAsync(sql, new { orderID }) > 0;
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT o.*, 
                       c.CustomerName, c.ContactName as CustomerContactName, c.Address as CustomerAddress, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                       e.FullName as EmployeeName,
                       s.ShipperName, s.Phone as ShipperPhone
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE o.OrderID = @orderID";
            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            // Điều kiện lọc linh hoạt cho Status, Date và SearchValue
            string filterCondition = @"
                (@Status = 0 OR o.Status = @Status)
                AND (@FromTime IS NULL OR o.OrderTime >= @FromTime)
                AND (@ToTime IS NULL OR o.OrderTime <= @ToTime)
                AND (@SearchValue = N'' OR c.CustomerName LIKE @SearchValue 
                                       OR e.FullName LIKE @SearchValue 
                                       OR o.DeliveryAddress LIKE @SearchValue)";

            var parameters = new
            {
                Status = (int)input.Status,
                FromTime = input.DateFrom,
                ToTime = input.DateTo,
                SearchValue = $"%{input.SearchValue}%",
                Offset = (input.Page - 1) * input.PageSize,
                PageSize = input.PageSize
            };

            string countSql = $@"
                SELECT COUNT(*) 
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                WHERE {filterCondition}";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

            string dataSql = $@"
                SELECT o.*, 
                       c.CustomerName, c.ContactName as CustomerContactName, c.Address as CustomerAddress, c.Phone as CustomerPhone, c.Email as CustomerEmail,
                       e.FullName as EmployeeName,
                       s.ShipperName, s.Phone as ShipperPhone
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                WHERE {filterCondition}
                ORDER BY o.OrderTime DESC, o.OrderID DESC";

            if (input.PageSize > 0)
                dataSql += " OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var dataItems = await connection.QueryAsync<OrderViewInfo>(dataSql, parameters);

            return new PagedResult<OrderViewInfo>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems.ToList()
            };
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                UPDATE Orders
                SET CustomerID = @CustomerID, OrderTime = @OrderTime, DeliveryProvince = @DeliveryProvince, 
                    DeliveryAddress = @DeliveryAddress, EmployeeID = @EmployeeID, AcceptTime = @AcceptTime, 
                    ShipperID = @ShipperID, ShippedTime = @ShippedTime, FinishedTime = @FinishedTime, Status = @Status
                WHERE OrderID = @OrderID";
            
            return await connection.ExecuteAsync(sql, new
            {
                data.CustomerID,
                data.OrderTime,
                data.DeliveryProvince,
                data.DeliveryAddress,
                data.EmployeeID,
                data.AcceptTime,
                data.ShipperID,
                data.ShippedTime,
                data.FinishedTime,
                Status = (int)data.Status,
                data.OrderID
            }) > 0;
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "INSERT INTO OrderDetails (OrderID, ProductID, Quantity, SalePrice) VALUES (@OrderID, @ProductID, @Quantity, @SalePrice)";
            return await connection.ExecuteAsync(sql, data) > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "DELETE FROM OrderDetails WHERE OrderID = @orderID AND ProductID = @productID";
            return await connection.ExecuteAsync(sql, new { orderID, productID }) > 0;
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT od.*, p.ProductName, p.Photo, p.Unit
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                WHERE od.OrderID = @orderID AND od.ProductID = @productID";
            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(sql, new { orderID, productID });
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"
                SELECT od.*, p.ProductName, p.Photo, p.Unit
                FROM OrderDetails od
                JOIN Products p ON od.ProductID = p.ProductID
                WHERE od.OrderID = @orderID";
            var list = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID });
            return list.ToList();
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = "UPDATE OrderDetails SET Quantity = @Quantity, SalePrice = @SalePrice WHERE OrderID = @OrderID AND ProductID = @ProductID";
            return await connection.ExecuteAsync(sql, data) > 0;
        }
    }
}