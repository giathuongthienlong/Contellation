// Thêm mới: Interface thông tin vai trò RBAC từ bảng [Roles] phục vụ màn hình 06.1 Phân quyền.
namespace DTO.Interfaces.Authentication
{
    /// <summary>Hợp đồng dữ liệu danh mục vai trò phân quyền hệ thống.</summary>
    public interface In_RoleInfo
    {
        string RoleId { get; set; }
        string RoleCode { get; set; }
        string DisplayName { get; set; }
        string? Description { get; set; }
        byte ManagementLevel { get; set; }
        string ScopeType { get; set; }
        bool IsSystemRole { get; set; }
    }
}
