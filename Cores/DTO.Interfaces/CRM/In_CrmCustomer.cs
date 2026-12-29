// Thêm mới: Interface khách hàng CRM mẫu để chứng minh kiến trúc Shared Project đa module (HRM / CRM).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.CRM
{
    public interface In_CrmCustomer : In_TenantEntity<string>
    {
        string CustomerCode { get; set; }
        string FullName { get; set; }
        string? Phone { get; set; }
        string? Email { get; set; }
        string Status { get; set; }
    }
}
