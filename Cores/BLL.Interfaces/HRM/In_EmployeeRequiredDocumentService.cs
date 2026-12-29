// Thêm mới: Interface BLL giấy tờ hẹn nộp và cảnh báo quá hạn (A6).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_EmployeeRequiredDocumentService : In_TenantCrudService<In_EmployeeRequiredDocument, int>
    {
        Task<List<In_EmployeeRequiredDocument>> GetOverdueDocumentsAsync(HrmJwtPrincipal principal, DateTime? asOfDate = null, CancellationToken ct = default);
    }
}
