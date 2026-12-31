// Thêm mới: Interface Repository quản lý lịch sử đồng bộ máy chấm công và nhập file chấm công.
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_AttendanceImportLogRepository : In_TenantRepository<In_AttendanceImportLog, long>
    {
    }
}
