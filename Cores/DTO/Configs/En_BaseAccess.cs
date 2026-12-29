using DTO.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace DTO.Configs
{
    public abstract class En_BaseAccess : In_BaseAccess
    {
        // Thay đổi: Khôi phục mặc định string.Empty — tránh ghi cứng thông tin đăng nhập mặc định trên nhánh chính.
        private string _UsernameOrEmail = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [Display(Name = "Tên đăng nhập hoặc Email")]
        public string UsernameOrEmail
        {
            get { return _UsernameOrEmail; }
            set { _UsernameOrEmail = value; }
        }

        // Thay đổi: Khôi phục mặc định string.Empty — tránh ghi cứng mật khẩu mặc định trong mã nguồn.
        private string _Password = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(128, MinimumLength = 6, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [Display(Name = "Mật khẩu")]
        public string Password
        {
            get { return _Password; }
            set { _Password = value; }
        }
    }
}
