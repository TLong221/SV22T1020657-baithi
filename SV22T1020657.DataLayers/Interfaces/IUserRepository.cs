using SV22T1020657.Models.Entities;

namespace SV22T1020657.DataLayers.Interfaces
{
    public interface IUserRepository
    {
        /// <summary>
        /// Lấy thông tin người dùng dựa vào Email
        /// </summary>
        User? GetByEmail(string email);

        /// <summary>
        /// Thêm người dùng mới vào Database
        /// Trả về true nếu thành công, false nếu thất bại
        /// </summary>
        bool Add(User user);

        /// <summary>
        /// Lấy thông tin người dùng dựa vào ID
        /// </summary>
        User? GetById(int id);

        /// <summary>
        /// Cập nhật thông tin người dùng hiện tại
        /// </summary>
        void Update(User user);
    }
}