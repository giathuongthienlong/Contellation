// Thêm mới: Interface BLL phân hệ ViolationType (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_ViolationTypeService : In_TenantCrudService<In_ViolationType, string>
    {
    }
}
