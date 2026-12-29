// Thêm mới: Interface DAL đánh giá thử việc nhân sự (A6).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeProbationEvaluationRepository : In_TenantRepository<In_EmployeeProbationEvaluation, int> { }
}
