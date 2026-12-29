// Thêm mới: Interface BLL phân hệ PerformanceReview (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_PerformanceReviewService : In_TenantCrudService<In_PerformanceReview, int>
    {
    }
}
