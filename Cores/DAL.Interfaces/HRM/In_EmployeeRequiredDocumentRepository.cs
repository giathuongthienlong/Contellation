// Thêm mới: Interface DAL giấy tờ hẹn nộp của nhân sự (A6).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_EmployeeRequiredDocumentRepository : In_TenantRepository<In_EmployeeRequiredDocument, int> { }
}
