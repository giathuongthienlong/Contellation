// Thêm mới: Interface DAL số dư phép năm nhân sự (A5).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeLeaveBalanceRepository : In_TenantRepository<In_EmployeeLeaveBalance, int> { }
}
