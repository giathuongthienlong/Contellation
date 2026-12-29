// Thêm mới: Interface BLL bằng chứng vi phạm (A1).
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeViolationEvidenceService : In_TenantCrudService<In_EmployeeViolationEvidence, int> { }
}
