// Thêm mới: Interface BLL khách hàng CRM (chứng minh kiến trúc Shared Project đa module HRM / CRM).
using BLL.Interfaces.HRM;
using DTO.Interfaces.CRM;

namespace BLL.Interfaces.CRM
{
    public interface In_CrmCustomerService : In_TenantCrudService<In_CrmCustomer, string>
    {
    }
}
