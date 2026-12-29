// Thêm mới: Interface BLL phân hệ PerformanceReviewCycle (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_PerformanceReviewCycleService : In_TenantCrudService<In_PerformanceReviewCycle, string>
    {
    }
}
