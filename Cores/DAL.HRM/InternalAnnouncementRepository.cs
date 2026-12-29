// Thêm mới: Repository phân hệ InternalAnnouncement sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class InternalAnnouncementRepository : TenantRepositoryBase<In_InternalAnnouncement, En_InternalAnnouncement, int>, In_InternalAnnouncementRepository
    {
        public InternalAnnouncementRepository(In_HrmDbContext db) : base(db) { }
    }
}
