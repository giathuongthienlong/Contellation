// Thêm mới: Repository phân hệ RewardType sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class RewardTypeRepository : TenantRepositoryBase<In_RewardType, En_RewardType, string>, In_RewardTypeRepository
    {
        public RewardTypeRepository(In_HrmDbContext db) : base(db) { }
    }
}
