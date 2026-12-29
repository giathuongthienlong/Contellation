// Thêm mới: Repository phân hệ EmployeeReward sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class EmployeeRewardRepository : TenantRepositoryBase<In_EmployeeReward, En_EmployeeReward, int>, In_EmployeeRewardRepository
    {
        public EmployeeRewardRepository(In_HrmDbContext db) : base(db) { }
    }
}
