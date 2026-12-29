// Thêm mới: Thực thể kết quả kiểm tra quyền người dùng (tách từ AuthDtos.cs sang chuẩn En_/In_).
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public sealed class En_UserPermissionCheck : In_UserPermissionCheck
    {
        public bool IsAllowed { get; set; }
        public string DecisionSource { get; set; } = string.Empty;
        public byte ManagementLevel { get; set; }
        public string ScopeType { get; set; } = "Self";
    }
}
