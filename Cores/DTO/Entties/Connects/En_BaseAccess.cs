using Contellation.General;
using DTO.Interfaces;

namespace DTO.Entties.Connects
{
    public abstract class En_BaseAccess : OnChanged, In_BaseAccess
    {
        // Thay đổi: Khôi phục mặc định string.Empty — tránh ghi cứng thông tin đăng nhập mặc định trên nhánh chính.
        private string _UserName = string.Empty;
        public string UsernameOrEmail
        {
            get { return _UserName; }
            set { _UserName = value; OnPropertyChanged(nameof(UsernameOrEmail)); }
        }

        // Thay đổi: Khôi phục mặc định string.Empty — tránh ghi cứng mật khẩu mặc định trong mã nguồn.
        private string _Password = string.Empty;
        public string Password
        {
            get { return _Password; }
            set { _Password = value; OnPropertyChanged(nameof(Password)); }
        }
    }
}
