// Thêm mới: Service nghiệp vụ ViolationType kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class ViolationTypeService : TenantCrudServiceBase<In_ViolationType, string>, In_ViolationTypeService
    {
        protected override string CacheScope => "hrm_violationtype";
        public ViolationTypeService(In_ViolationTypeRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
