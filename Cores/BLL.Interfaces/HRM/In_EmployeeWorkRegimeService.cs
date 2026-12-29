// Thêm mới: Interface BLL gán chế độ công nhân sự (A4).
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeWorkRegimeService : In_TenantCrudService<In_EmployeeWorkRegime, int> { }
}
