// Thêm mới: Interface BLL phân hệ EmployeeViolation (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeViolationService : In_TenantCrudService<In_EmployeeViolation, int>
    {
        Task<int> ApproveAsync(HrmJwtPrincipal principal, int id, bool approve, CancellationToken ct = default);
    }
}
