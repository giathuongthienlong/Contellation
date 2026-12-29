// Thêm mới: Interface số dư phép năm theo từng nhân viên & năm (A5).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeLeaveBalance : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string LeaveTypeId { get; set; }
        int LeaveYear { get; set; }
        decimal EntitlementDays { get; set; }
        decimal CarriedOverDays { get; set; }
        decimal UsedDays { get; set; }
        decimal RemainingDays { get; set; }
        string? Note { get; set; }
    }
}
