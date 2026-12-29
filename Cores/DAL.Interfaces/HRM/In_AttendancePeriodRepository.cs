// Thêm mới: Interface DAL kỳ công (A3).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_AttendancePeriodRepository : In_TenantRepository<In_AttendancePeriod, string> { }
}
