// Thêm mới: Service nghiệp vụ EmploymentContract kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmploymentContractService : TenantCrudServiceBase<In_EmploymentContract, int>, In_EmploymentContractService
    {
        protected override string CacheScope => "hrm_employmentcontract";
        public EmploymentContractService(In_EmploymentContractRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
