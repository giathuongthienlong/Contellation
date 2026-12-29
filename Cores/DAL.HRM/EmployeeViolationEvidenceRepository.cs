// Thêm mới: Repository bằng chứng vi phạm kế thừa TenantRepositoryBase (100% sinh SQL tự động) (A1).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeViolationEvidenceRepository : TenantRepositoryBase<In_EmployeeViolationEvidence, En_EmployeeViolationEvidence, int>, In_EmployeeViolationEvidenceRepository
    {
        public EmployeeViolationEvidenceRepository(In_HrmDbContext db) : base(db) { }
    }
}
