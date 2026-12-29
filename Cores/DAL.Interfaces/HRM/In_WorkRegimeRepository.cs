// Thêm mới: Interface DAL chế độ công (A4).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_WorkRegimeRepository : In_TenantRepository<In_WorkRegime, string> { }
}
