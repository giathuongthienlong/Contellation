// Thêm mới: Repository khách hàng CRM kế thừa TenantRepositoryBase (tự sinh truy vấn & lọc CompanyId).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.CRM;
using DTO.CRM;
using DTO.Interfaces.CRM;

namespace DAL.CRM
{
    public sealed class CrmCustomerRepository : TenantRepositoryBase<In_CrmCustomer, En_CrmCustomer, string>, In_CrmCustomerRepository
    {
        public CrmCustomerRepository(In_HrmDbContext db) : base(db) { }
    }
}
