// Thêm mới: Interface BLL quan hệ gia đình nhân sự (A6).
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeFamilyService : In_TenantCrudService<In_EmployeeFamily, int> { }
}
