// Thêm mới: Repository lịch sử đồng bộ máy chấm công và nhập file chấm công.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class AttendanceImportLogRepository : TenantRepositoryBase<In_AttendanceImportLog, En_AttendanceImportLog, long>, In_AttendanceImportLogRepository
    {
        public AttendanceImportLogRepository(In_HrmDbContext db) : base(db) { }
    }
}
