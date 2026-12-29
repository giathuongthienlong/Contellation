// Thêm mới: Interface BLL phân hệ TrainingCourse (đa công ty + cache + tự sinh truy vấn).
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_TrainingCourseService : In_TenantCrudService<In_TrainingCourse, string>
    {
    }
}
