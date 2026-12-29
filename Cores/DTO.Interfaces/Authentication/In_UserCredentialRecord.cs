// Thêm mới: Interface bản ghi thông tin xác thực nội bộ phục vụ tính băm PBKDF2 khi đăng nhập (tách từ AuthDtos.cs).
namespace DTO.Interfaces.Authentication
{
    public interface In_UserCredentialRecord
    {
        Guid UserId { get; set; }
        string Username { get; set; }
        byte[] PasswordHash { get; set; }
        byte[] PasswordSalt { get; set; }
        int PasswordIterations { get; set; }
    }
}
