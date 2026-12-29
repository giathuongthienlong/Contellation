// Thêm mới: Interface Repository phân hệ PerformanceReviewCycle (kế thừa In_TenantRepository dùng bộ tự sinh truy vấn đa công ty).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_PerformanceReviewCycleRepository : In_TenantRepository<In_PerformanceReviewCycle, string>
    {
    }
}
