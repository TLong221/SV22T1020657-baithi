using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models.Entities;
using System;

namespace SV22T1020657.BusinessLayers
{
    public class UserService
    {
        private readonly IUserRepository _repo;

        public UserService(IUserRepository repo)
        {
            _repo = repo;
        }

        /// <summary>
        /// Đăng nhập hệ thống
        /// </summary>
        public User? Login(string email, string password)
        {
            var user = _repo.GetByEmail(email);
            if (user == null || user.Password != password)
                return null;

            return user;
        }

        /// <summary>
        /// Tìm người dùng theo Email
        /// </summary>
        public User? GetByEmail(string email)
        {
            return _repo.GetByEmail(email);
        }

        /// <summary>
        /// Đăng ký người dùng mới 
        /// </summary>
        public bool Register(User user)
        {
            if (user == null) return false;

            try
            {
               
                return _repo.Add(user);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Tìm người dùng theo ID
        /// </summary>
        public User? GetById(int id)
        {
            return _repo.GetById(id);
        }

        /// <summary>
        /// Cập nhật thông tin người dùng
        /// </summary>
        public void Update(User user)
        {
            if (user == null) return;

            var existingUser = _repo.GetById(user.UserId);
            if (existingUser == null) return;

            user.Password = existingUser.Password;
            _repo.Update(user);
        }

        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        public bool ChangePassword(int userId, string oldPassword, string newPassword)
        {
            var user = _repo.GetById(userId);
            if (user == null) return false;

            if (user.Password != oldPassword)
                return false;

            user.Password = newPassword;
            _repo.Update(user);

            return true;
        }
    }
}