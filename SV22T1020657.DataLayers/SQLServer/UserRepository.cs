using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Entities;
using System.Data;

namespace SV22T1020657.DataLayers.SQLServer
{
    public class UserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public UserRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy thông tin người dùng bằng Email
        /// </summary>
        public User? GetByEmail(string email)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                
                string sql = @"SELECT CustomerID as UserId, 
                                      CustomerName as FullName, 
                                      Email, 
                                      Password,
                                      Province,
                                      Address,
                                      Phone
                               FROM Customers 
                               WHERE Email = @email";
                return connection.QueryFirstOrDefault<User>(sql, new { email });
            }
        }

        /// <summary>
        /// Thêm khách hàng mới (Đăng ký)
        /// </summary>
        public bool Add(User user)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                
                string sql = @"INSERT INTO Customers (CustomerName, ContactName, Province, Address, Phone, Email, Password, IsLocked)
                               VALUES (@FullName, @FullName, @Province, @Address, @Phone, @Email, @Password, 0)";

            
                var parameters = new
                {
                    FullName = user.FullName ?? "",
                    Email = user.Email ?? "",
                    Password = user.Password ?? "",
                    Province = user.Province ?? "",
                    Address = user.Address ?? "",
                    Phone = user.Phone ?? ""
                };

                int rowsAffected = connection.Execute(sql, parameters);
                return rowsAffected > 0;
            }
        }

        /// <summary>
        /// Lấy thông tin người dùng bằng ID
        /// </summary>
        public User? GetById(int id)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                string sql = @"SELECT CustomerID as UserId, 
                                      CustomerName as FullName, 
                                      Email, 
                                      Password,
                                      Province,
                                      Address,
                                      Phone
                               FROM Customers 
                               WHERE CustomerID = @id";
                return connection.QueryFirstOrDefault<User>(sql, new { id });
            }
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng
        /// </summary>
        public void Update(User user)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
              
                string sql = @"UPDATE Customers 
                               SET CustomerName = @FullName,
                                   ContactName = @FullName,
                                   Email = @Email,
                                   Password = @Password,
                                   Province = @Province,
                                   Address = @Address,
                                   Phone = @Phone
                               WHERE CustomerID = @UserId";
                connection.Execute(sql, user);
            }
        }
    }
}