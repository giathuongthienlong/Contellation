// Thêm mới: Interface DAL quan hệ gia đình nhân sự (A6).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeFamilyRepository : In_TenantRepository<In_EmployeeFamily, int> { }
}
