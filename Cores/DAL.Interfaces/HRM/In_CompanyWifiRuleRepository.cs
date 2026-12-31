// Thêm mới: Interface Repository quản lý danh sách Wi-Fi nội bộ và dải IP chấm công theo công ty.
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_CompanyWifiRuleRepository : In_TenantRepository<In_CompanyWifiRule, string>
    {
        Task<List<In_CompanyWifiRule>> GetActiveRulesByCompanyAsync(string companyId, CancellationToken ct = default);
    }
}
