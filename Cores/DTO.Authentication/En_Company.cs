// Thêm mới: Thực thể công ty ánh xạ bảng [UserManagement].[dbo].[Company] phục vụ đa công ty.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    [SqlTable("Company", Schema = "dbo")]
    public sealed class En_Company : In_Company
    {
        [SqlKey]
        public string Id { get; set; } = string.Empty;
        public string CompanyCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? ParentCompanyId { get; set; }
        public string HierarchyPath { get; set; } = "/";
        public int HierarchyLevel { get; set; }
        public string? TaxCode { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;

        [SqlIgnore]
        public bool IsDefault { get; set; }
    }
}
