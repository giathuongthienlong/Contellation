// Thêm mới: Service chế độ công theo công ty (A4).
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class WorkRegimeService : TenantCrudServiceBase<In_WorkRegime, string>, In_WorkRegimeService
    {
        protected override string CacheScope => "hrm:work-regimes";
        public WorkRegimeService(In_WorkRegimeRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
