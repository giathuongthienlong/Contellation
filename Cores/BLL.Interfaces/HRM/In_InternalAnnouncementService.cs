// Thêm mới: Interface BLL phân hệ InternalAnnouncement (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_InternalAnnouncementService : In_TenantCrudService<In_InternalAnnouncement, int>
    {
    }
}
