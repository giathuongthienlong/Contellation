// Thêm mới: Repository phân hệ TrainingEnrollment sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class TrainingEnrollmentRepository : TenantRepositoryBase<In_TrainingEnrollment, En_TrainingEnrollment, int>, In_TrainingEnrollmentRepository
    {
        public TrainingEnrollmentRepository(In_HrmDbContext db) : base(db) { }
    }
}
