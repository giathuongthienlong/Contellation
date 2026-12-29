namespace DTO.Interfaces
{
    public interface In_BaseAccess
    {
        /// <summary>
        /// Tên đăng nhập
        /// </summary>
        string UsernameOrEmail { get; set; }

        /// <summary>
        /// Mật khẩu đăng nhập
        /// </summary>
        string Password { get; set; }
    }
}
