// Thêm mới: Interface BLL phân hệ EmploymentContract (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmploymentContractService : In_TenantCrudService<In_EmploymentContract, int>
    {
    }
}
