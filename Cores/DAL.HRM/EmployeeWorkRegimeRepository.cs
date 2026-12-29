// Thêm mới: Repository gán chế độ công cho nhân sự kế thừa TenantRepositoryBase (A4).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeWorkRegimeRepository : TenantRepositoryBase<In_EmployeeWorkRegime, En_EmployeeWorkRegime, int>, In_EmployeeWorkRegimeRepository
    {
        public EmployeeWorkRegimeRepository(In_HrmDbContext db) : base(db) { }
    }
}
