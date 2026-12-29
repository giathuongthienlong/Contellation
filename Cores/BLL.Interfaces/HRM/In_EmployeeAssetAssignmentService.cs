// Thêm mới: Interface BLL phân hệ EmployeeAssetAssignment (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeAssetAssignmentService : In_TenantCrudService<In_EmployeeAssetAssignment, int>
    {
    }
}
