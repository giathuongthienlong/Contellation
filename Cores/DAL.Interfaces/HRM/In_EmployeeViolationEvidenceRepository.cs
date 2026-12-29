// Thêm mới: Interface DAL bằng chứng vi phạm (A1).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeViolationEvidenceRepository : In_TenantRepository<In_EmployeeViolationEvidence, int> { }
}
