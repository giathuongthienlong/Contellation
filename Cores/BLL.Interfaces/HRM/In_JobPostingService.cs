// Thêm mới: Interface BLL phân hệ JobPosting (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_JobPostingService : In_TenantCrudService<In_JobPosting, string>
    {
    }
}
