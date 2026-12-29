// Thêm mới: Service nghiệp vụ CompanyAsset kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class CompanyAssetService : TenantCrudServiceBase<In_CompanyAsset, string>, In_CompanyAssetService
    {
        protected override string CacheScope => "hrm_companyasset";
        public CompanyAssetService(In_CompanyAssetRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
