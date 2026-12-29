// Thêm mới: Interface DAL khiếu nại vi phạm (A1).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeViolationAppealRepository : In_TenantRepository<In_EmployeeViolationAppeal, int> { }
}
