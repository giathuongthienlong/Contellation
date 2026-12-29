// Thêm mới: Interface BLL số dư phép năm nhân sự (tự động trừ phép khi duyệt đơn nghỉ) (A5).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeLeaveBalanceService : In_TenantCrudService<In_EmployeeLeaveBalance, int>
    {
        Task<In_EmployeeLeaveBalance> ConsumeLeaveAsync(HrmJwtPrincipal principal, string employeeId, string leaveTypeId, int leaveYear, decimal days, CancellationToken ct = default);
    }
}
