// Thêm mới: Service quản lý danh sách Wi-Fi nội bộ (SSID/BSSID) và kiểm tra dải IP/CIDR khi chấm công trên Mobile.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.Interfaces.HRM;
using System.Net;

namespace BLL.HRM
{
    public sealed class CompanyWifiRuleService : TenantCrudServiceBase<In_CompanyWifiRule, string>, In_CompanyWifiRuleService
    {
        private readonly In_CompanyWifiRuleRepository _wifiRepo;

        protected override string CacheScope => "hrm:wifi-rules";

        public CompanyWifiRuleService(In_CompanyWifiRuleRepository repo, In_CacheService cache) : base(repo, cache)
        {
            _wifiRepo = repo;
        }

        public async Task<(bool Allowed, string Reason, string? MatchedRuleName)> VerifyWifiAsync(
            string companyId,
            string? ssid,
            string? bssid,
            string? remoteIp,
            CancellationToken ct = default)
        {
            List<In_CompanyWifiRule> rules = await _wifiRepo.GetActiveRulesByCompanyAsync(companyId, ct).ConfigureAwait(false);
            if (rules.Count == 0)
                return (false, "Công ty chưa cấu hình danh sách Wi-Fi nội bộ hoặc dải IP được phép chấm công.", null);

            string cleanSsid = (ssid ?? string.Empty).Trim();
            string cleanBssid = (bssid ?? string.Empty).Trim().Replace("-", ":").ToUpperInvariant();
            string cleanIp = NormalizeIp(remoteIp);

            foreach (In_CompanyWifiRule rule in rules)
            {
                bool hasSsidRule = !string.IsNullOrWhiteSpace(rule.WifiSsid);
                bool hasBssidRule = !string.IsNullOrWhiteSpace(rule.WifiBssid);
                bool hasIpRule = !string.IsNullOrWhiteSpace(rule.AllowedIpCidr);

                if (!hasSsidRule && !hasBssidRule && !hasIpRule) continue;

                bool ssidOk = !hasSsidRule || string.Equals(cleanSsid, rule.WifiSsid!.Trim(), StringComparison.OrdinalIgnoreCase);
                bool bssidOk = !hasBssidRule || string.Equals(cleanBssid, rule.WifiBssid!.Trim().Replace("-", ":").ToUpperInvariant(), StringComparison.OrdinalIgnoreCase);
                bool ipOk = !hasIpRule || IsIpInCidr(cleanIp, rule.AllowedIpCidr!);

                if (ssidOk && bssidOk && ipOk)
                    return (true, "Hợp lệ.", rule.RuleName);
            }

            return (false, $"Wi-Fi hoặc mạng hiện tại (SSID='{cleanSsid}', IP='{cleanIp}') không thuộc danh sách mạng nội bộ được phép của công ty.", null);
        }

        private static string NormalizeIp(string? rawIp)
        {
            if (string.IsNullOrWhiteSpace(rawIp)) return string.Empty;
            string ip = rawIp.Trim();
            if (ip.StartsWith("::ffff:", StringComparison.OrdinalIgnoreCase))
                ip = ip.Substring(7);
            if (ip == "::1")
                ip = "127.0.0.1";
            return ip;
        }

        /// <summary>Kiểm tra địa chỉ IP nằm trong dải CIDR (hỗ trợ cả IPv4 và IPv6, thuần .NET BCL).</summary>
        public static bool IsIpInCidr(string ipText, string cidrText)
        {
            if (string.IsNullOrWhiteSpace(ipText) || string.IsNullOrWhiteSpace(cidrText))
                return false;

            string[] parts = cidrText.Trim().Split('/');
            if (!IPAddress.TryParse(ipText, out IPAddress? ip) || !IPAddress.TryParse(parts[0], out IPAddress? network))
                return false;

            byte[] ipBytes = ip.GetAddressBytes();
            byte[] netBytes = network.GetAddressBytes();
            if (ipBytes.Length != netBytes.Length) return false;

            int maxBits = ipBytes.Length * 8;
            int prefixLen = parts.Length == 2 && int.TryParse(parts[1], out int parsed) ? parsed : maxBits;
            if (prefixLen < 0 || prefixLen > maxBits) return false;

            int fullBytes = prefixLen / 8;
            int remBits = prefixLen % 8;

            for (int i = 0; i < fullBytes; i++)
            {
                if (ipBytes[i] != netBytes[i]) return false;
            }
            if (remBits > 0)
            {
                byte mask = (byte)(0xFF << (8 - remBits));
                if ((ipBytes[fullBytes] & mask) != (netBytes[fullBytes] & mask)) return false;
            }
            return true;
        }
    }
}
