// Thêm mới: Interface Repository quản lý bản ghi quẹt chấm công gốc và kiểm tra trùng mã băm.
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_AttendanceRawPunchRepository : In_TenantRepository<In_AttendanceRawPunch, long>
    {
        Task<bool> ExistsByHashAsync(string companyId, string punchHash, CancellationToken ct = default);
    }
}
