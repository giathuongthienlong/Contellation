// Thêm mới: Interface Repository phân hệ PerformanceReview (kế thừa In_TenantRepository dùng bộ tự sinh truy vấn đa công ty).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_PerformanceReviewRepository : In_TenantRepository<In_PerformanceReview, int>
    {
    }
}
