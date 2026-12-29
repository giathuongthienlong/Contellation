// Thêm mới: Service nghiệp vụ EmployeeAssetAssignment kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeAssetAssignmentService : TenantCrudServiceBase<In_EmployeeAssetAssignment, int>, In_EmployeeAssetAssignmentService
    {
        protected override string CacheScope => "hrm_employeeassetassignment";
        public EmployeeAssetAssignmentService(In_EmployeeAssetAssignmentRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
