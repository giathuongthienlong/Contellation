// Thêm mới: Repository phân hệ TrainingCourse sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class TrainingCourseRepository : TenantRepositoryBase<In_TrainingCourse, En_TrainingCourse, string>, In_TrainingCourseRepository
    {
        public TrainingCourseRepository(In_HrmDbContext db) : base(db) { }
    }
}
