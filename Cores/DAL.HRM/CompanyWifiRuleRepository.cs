// Thêm mới: Repository quản lý quy tắc Wi-Fi nội bộ / dải IP chấm công theo công ty.
using Contellation.General.Interfaces.Server;
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class CompanyWifiRuleRepository : TenantRepositoryBase<In_CompanyWifiRule, En_CompanyWifiRule, string>, In_CompanyWifiRuleRepository
    {
        public CompanyWifiRuleRepository(In_HrmDbContext db) : base(db) { }

        public Task<List<In_CompanyWifiRule>> GetActiveRulesByCompanyAsync(string companyId, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { OrderBy = nameof(En_CompanyWifiRule.Id) };
            filter.Equals[nameof(En_CompanyWifiRule.CompanyId)] = companyId;
            filter.Equals[nameof(En_CompanyWifiRule.IsActive)] = true;
            filter.Equals[nameof(En_CompanyWifiRule.IsDeleted)] = false;
            return Sql.SelectAsync<In_CompanyWifiRule, En_CompanyWifiRule>(filter, ct);
        }
    }
}
