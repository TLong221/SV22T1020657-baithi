using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020657.Models.Security;
using System.Threading.Tasks;

namespace SV22T1020657.Admin.AppCodes
{
    public static class SecurityDataServer
    {
        /// <summary>
        /// Xác thực nhân viên đăng nhập
        /// </summary>
        public static async Task<UserAccount?> AuthenticateEmployeeAsync(string username, string password)
        {
            string connectionString = SV22T1020657.BusinessLayers.Configuration.ConnectionString;

            // Mã hóa mật khẩu đầu vào sang MD5 để so sánh với DB
            string hashedPassword = CryptHelper.HashMD5(password);

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                string sql = @"SELECT EmployeeID as UserId, 
                                      Email as UserName, 
                                      FullName as DisplayName, 
                                      Email, 
                                      Photo, 
                                      RoleNames 
                               FROM Employees 
                               WHERE Email = @Email AND Password = @Password";

                // Truy vấn so sánh mật khẩu đã được băm MD5
                var user = await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new
                {
                    Email = username,
                    Password = hashedPassword
                });

                return user;
            }
        }

        /// <summary>
        /// Cập nhật mật khẩu mới cho nhân viên vào Cơ sở dữ liệu
        /// </summary>
        public static async Task<bool> ChangePasswordAsync(string username, string newPassword)
        {
            string connectionString = SV22T1020657.BusinessLayers.Configuration.ConnectionString;
            string hashedNewPassword = CryptHelper.HashMD5(newPassword);

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                string sql = @"UPDATE Employees 
                               SET Password = @Password 
                               WHERE Email = @Email";

            
                int rowsAffected = await connection.ExecuteAsync(sql, new
                {
                    Email = username,
                    Password = hashedNewPassword
                });

                return rowsAffected > 0;
            }
        }
    }
}