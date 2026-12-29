// Thêm mới: Repository phân hệ PerformanceReviewCycle sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class PerformanceReviewCycleRepository : TenantRepositoryBase<In_PerformanceReviewCycle, En_PerformanceReviewCycle, string>, In_PerformanceReviewCycleRepository
    {
        public PerformanceReviewCycleRepository(In_HrmDbContext db) : base(db) { }
    }
}
