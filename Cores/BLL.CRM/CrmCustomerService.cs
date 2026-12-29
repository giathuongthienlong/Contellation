// Thêm mới: Service khách hàng CRM kế thừa TenantCrudServiceBase (đa công ty + cache + tự sinh truy vấn).
using BLL.Interfaces.Caching;
using BLL.Interfaces.CRM;
using BLL.Services;
using DAL.Interfaces.CRM;
using DTO.Interfaces.CRM;

namespace BLL.CRM
{
    public sealed class CrmCustomerService : TenantCrudServiceBase<In_CrmCustomer, string>, In_CrmCustomerService
    {
        protected override string CacheScope => "crm_customers";
        public CrmCustomerService(In_CrmCustomerRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
