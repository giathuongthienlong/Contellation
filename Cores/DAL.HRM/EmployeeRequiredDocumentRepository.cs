// Thêm mới: Repository giấy tờ hẹn nộp nhân sự kế thừa TenantRepositoryBase (A6).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeRequiredDocumentRepository : TenantRepositoryBase<In_EmployeeRequiredDocument, En_EmployeeRequiredDocument, int>, In_EmployeeRequiredDocumentRepository
    {
        public EmployeeRequiredDocumentRepository(In_HrmDbContext db) : base(db) { }
    }
}
