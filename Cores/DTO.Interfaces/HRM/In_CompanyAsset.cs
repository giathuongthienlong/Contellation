// Thêm mới: Interface tài sản công ty.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_CompanyAsset : In_TenantEntity<string>
    {
        string AssetCode { get; set; }
        string DisplayName { get; set; }
        string? Category { get; set; }
        string? SerialNumber { get; set; }
        DateTime? PurchaseDate { get; set; }
        string AssetStatus { get; set; }
    }
}
