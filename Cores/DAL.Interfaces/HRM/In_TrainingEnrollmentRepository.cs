// Thêm mới: Interface Repository phân hệ TrainingEnrollment (kế thừa In_TenantRepository dùng bộ tự sinh truy vấn đa công ty).
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_TrainingEnrollmentRepository : In_TenantRepository<In_TrainingEnrollment, int>
    {
    }
}
