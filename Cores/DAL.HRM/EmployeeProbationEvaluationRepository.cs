// Thêm mới: Repository đánh giá thử việc nhân sự kế thừa TenantRepositoryBase (A6).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeProbationEvaluationRepository : TenantRepositoryBase<In_EmployeeProbationEvaluation, En_EmployeeProbationEvaluation, int>, In_EmployeeProbationEvaluationRepository
    {
        public EmployeeProbationEvaluationRepository(In_HrmDbContext db) : base(db) { }
    }
}
