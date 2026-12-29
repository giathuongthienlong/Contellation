// Thêm mới: Service nghiệp vụ InternalAnnouncement kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class InternalAnnouncementService : TenantCrudServiceBase<In_InternalAnnouncement, int>, In_InternalAnnouncementService
    {
        protected override string CacheScope => "hrm_internalannouncement";
        public InternalAnnouncementService(In_InternalAnnouncementRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
