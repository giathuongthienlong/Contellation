// Thêm mới: Interface DTO ánh xạ bảng [CompanyWifiRule] cấu hình Wi-Fi nội bộ và dải IP được phép chấm công theo công ty.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_CompanyWifiRule : In_TenantEntity<string>
    {
        string RuleName { get; set; }
        string? WifiSsid { get; set; }
        string? WifiBssid { get; set; }
        string? AllowedIpCidr { get; set; }
        string? Location { get; set; }
        bool IsActive { get; set; }
    }
}
