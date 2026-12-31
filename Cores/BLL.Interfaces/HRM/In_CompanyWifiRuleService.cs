// Thêm mới: Interface Service quản lý danh sách Wi-Fi nội bộ và dải IP được phép chấm công theo công ty.
using BLL.Interfaces;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_CompanyWifiRuleService : In_TenantCrudService<In_CompanyWifiRule, string>
    {
        Task<(bool Allowed, string Reason, string? MatchedRuleName)> VerifyWifiAsync(string companyId, string? ssid, string? bssid, string? remoteIp, CancellationToken ct = default);
    }
}
