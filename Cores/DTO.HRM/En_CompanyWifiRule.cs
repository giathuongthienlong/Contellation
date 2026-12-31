// Thêm mới: Thực thể cấu hình Wi-Fi nội bộ / dải IP chấm công [CompanyWifiRule].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("CompanyWifiRule", Schema = "dbo")]
    public sealed class En_CompanyWifiRule : En_TenantEntity<string>, In_CompanyWifiRule
    {
        [SqlKey]
        [Required]
        [StringLength(20)]
        public override string Id { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string RuleName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? WifiSsid { get; set; }

        [StringLength(32)]
        public string? WifiBssid { get; set; }

        [StringLength(64)]
        public string? AllowedIpCidr { get; set; }

        [StringLength(200)]
        public string? Location { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
