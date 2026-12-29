// Thêm mới: Interface BLL phân hệ CandidateApplication (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_CandidateApplicationService : In_TenantCrudService<In_CandidateApplication, int>
    {
    }
}
