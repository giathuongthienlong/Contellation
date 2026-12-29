// Thêm mới: Interface DAL gán chế độ công cho nhân sự (A4).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeWorkRegimeRepository : In_TenantRepository<In_EmployeeWorkRegime, int> { }
}
