// Thêm mới: Interface Repository phân hệ CompanyAsset (kế thừa In_TenantRepository dùng bộ tự sinh truy vấn đa công ty).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_CompanyAssetRepository : In_TenantRepository<In_CompanyAsset, string>
    {
    }
}
