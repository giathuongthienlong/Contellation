// Thêm mới: Interface cấp phát và thu hồi tài sản cho nhân viên.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeAssetAssignment : In_TenantEntity<int>
    {
        string IdAsset { get; set; }
        string IdEmployee { get; set; }
        DateTime AssignedDate { get; set; }
        DateTime? ExpectedReturnDate { get; set; }
        DateTime? ReturnedDate { get; set; }
        string? ConditionOnAssign { get; set; }
        string? ConditionOnReturn { get; set; }
        string Status { get; set; }
    }
}
