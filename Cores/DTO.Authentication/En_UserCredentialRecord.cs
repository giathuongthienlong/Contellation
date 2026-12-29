// Thêm mới: Thực thể thông tin xác thực nội bộ (tách từ AuthDtos.cs sang chuẩn En_/In_).
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public sealed class En_UserCredentialRecord : In_UserCredentialRecord
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
        public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
        public int PasswordIterations { get; set; } = 100000;
    }
}
