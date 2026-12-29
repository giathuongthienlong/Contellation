// Thêm mới: Repository kỳ công kế thừa TenantRepositoryBase (A3).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class AttendancePeriodRepository : TenantRepositoryBase<In_AttendancePeriod, En_AttendancePeriod, string>, In_AttendancePeriodRepository
    {
        public AttendancePeriodRepository(In_HrmDbContext db) : base(db) { }
    }
}
