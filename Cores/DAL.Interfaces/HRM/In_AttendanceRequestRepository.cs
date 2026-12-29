// Thêm mới: Interface DAL đơn từ chấm công hợp nhất mở rộng (A2).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_AttendanceRequestRepository : In_TenantRepository<In_AttendanceRequest, long> { }
}
