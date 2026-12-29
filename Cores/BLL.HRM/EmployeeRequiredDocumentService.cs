// Thêm mới: Service giấy tờ hẹn nộp của nhân sự và cảnh báo quá hạn nộp (A6).
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class EmployeeRequiredDocumentService : TenantCrudServiceBase<In_EmployeeRequiredDocument, int>, In_EmployeeRequiredDocumentService
    {
        protected override string CacheScope => "hrm:employee-required-docs";
        public EmployeeRequiredDocumentService(In_EmployeeRequiredDocumentRepository repo, In_CacheService cache) : base(repo, cache) { }

        public async Task<List<In_EmployeeRequiredDocument>> GetOverdueDocumentsAsync(HrmJwtPrincipal principal, DateTime? asOfDate = null, CancellationToken ct = default)
        {
            DateTime cutoff = (asOfDate ?? DateTime.Today).Date;
            var filter = new SqlQueryFilter { PageIndex = 1, PageSize = 500, OrderBy = nameof(En_EmployeeRequiredDocument.DueDate) };
            filter.LessThanOrEqual[nameof(En_EmployeeRequiredDocument.DueDate)] = cutoff.AddDays(-1);
            var page = await _repo.GetPagedAsync(filter, ResolveAllowedCompanies(principal), ct).ConfigureAwait(false);
            return page.Items.Where(d =>
                d.SubmittedDate is null &&
                !string.Equals(d.Status, "Verified", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(d.Status, "Waived", StringComparison.OrdinalIgnoreCase)).ToList();
        }
    }
}
