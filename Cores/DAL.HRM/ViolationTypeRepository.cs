// Thêm mới: Repository phân hệ ViolationType sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class ViolationTypeRepository : TenantRepositoryBase<In_ViolationType, En_ViolationType, string>, In_ViolationTypeRepository
    {
        public ViolationTypeRepository(In_HrmDbContext db) : base(db) { }
    }
}
