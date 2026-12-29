// Thêm mới: Interface mô tả công ty trong cây đa công ty (tổng công ty -> công ty con).
namespace DTO.Interfaces.Authentication
{
    public interface In_Company
    {
        string Id { get; set; }
        string CompanyCode { get; set; }
        string DisplayName { get; set; }
        string? ParentCompanyId { get; set; }
        string HierarchyPath { get; set; }
        int HierarchyLevel { get; set; }
        string? TaxCode { get; set; }
        string? Address { get; set; }
        bool IsActive { get; set; }
        bool IsDefault { get; set; }
    }
}
