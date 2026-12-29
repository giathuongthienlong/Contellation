// Thêm mới: Interface BLL phân hệ TrainingEnrollment (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_TrainingEnrollmentService : In_TenantCrudService<In_TrainingEnrollment, int>
    {
    }
}
