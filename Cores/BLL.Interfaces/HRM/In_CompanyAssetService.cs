// Thêm mới: Interface BLL phân hệ CompanyAsset (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_CompanyAssetService : In_TenantCrudService<In_CompanyAsset, string>
    {
    }
}
