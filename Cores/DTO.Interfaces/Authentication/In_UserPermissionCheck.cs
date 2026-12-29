// Thêm mới: Interface kết quả kiểm tra quyền từ thủ tục [sp_CheckUserPermission] (tách từ AuthDtos.cs).
namespace DTO.Interfaces.Authentication
{
    public interface In_UserPermissionCheck
    {
        bool IsAllowed { get; set; }
        string DecisionSource { get; set; }
        byte ManagementLevel { get; set; }
        string ScopeType { get; set; }
    }
}
