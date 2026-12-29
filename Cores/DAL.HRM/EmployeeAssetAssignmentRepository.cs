// Thêm mới: Repository phân hệ EmployeeAssetAssignment sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeAssetAssignmentRepository : TenantRepositoryBase<In_EmployeeAssetAssignment, En_EmployeeAssetAssignment, int>, In_EmployeeAssetAssignmentRepository
    {
        public EmployeeAssetAssignmentRepository(In_HrmDbContext db) : base(db) { }
    }
}
