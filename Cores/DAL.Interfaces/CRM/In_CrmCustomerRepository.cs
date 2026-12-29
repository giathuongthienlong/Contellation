// Thêm mới: Interface Repository khách hàng CRM (chứng minh Shared Project đa module HRM / CRM).
using DAL.Interfaces.Access;
using DTO.Interfaces.CRM;

namespace DAL.Interfaces.CRM
{
    public interface In_CrmCustomerRepository : In_TenantRepository<In_CrmCustomer, string>
    {
    }
}
