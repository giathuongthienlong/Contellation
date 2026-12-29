// Thêm mới: Interface cấp quyền Menu cho từng Vai trò (A7).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.Authentication
{
    public interface In_RoleMenuAccess : In_AuditableEntity<int>
    {
        string RoleId { get; set; }
        string MenuId { get; set; }
        string? CompanyId { get; set; }
        bool CanView { get; set; }
        bool CanCreate { get; set; }
        bool CanUpdate { get; set; }
        bool CanDelete { get; set; }
        bool CanApprove { get; set; }
    }
}
