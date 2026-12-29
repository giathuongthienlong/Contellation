// Thêm mới: Repository phân hệ EmploymentContract sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmploymentContractRepository : TenantRepositoryBase<In_EmploymentContract, En_EmploymentContract, int>, In_EmploymentContractRepository
    {
        public EmploymentContractRepository(In_HrmDbContext db) : base(db) { }
    }
}
