// Thêm mới: Repository đơn từ chấm công hợp nhất mở rộng kế thừa TenantRepositoryBase (A2).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class AttendanceRequestRepository : TenantRepositoryBase<In_AttendanceRequest, En_AttendanceRequest, long>, In_AttendanceRequestRepository
    {
        public AttendanceRequestRepository(In_HrmDbContext db) : base(db) { }
    }
}
