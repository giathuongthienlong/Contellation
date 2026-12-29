// Thêm mới: Repository phân hệ PerformanceReview sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class PerformanceReviewRepository : TenantRepositoryBase<In_PerformanceReview, En_PerformanceReview, int>, In_PerformanceReviewRepository
    {
        public PerformanceReviewRepository(In_HrmDbContext db) : base(db) { }
    }
}
