// Thêm mới: Service nghiệp vụ RewardType kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class RewardTypeService : TenantCrudServiceBase<In_RewardType, string>, In_RewardTypeService
    {
        protected override string CacheScope => "hrm_rewardtype";
        public RewardTypeService(In_RewardTypeRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
