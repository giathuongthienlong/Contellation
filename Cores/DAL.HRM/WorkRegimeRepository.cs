// Thêm mới: Repository chế độ công kế thừa TenantRepositoryBase (A4).
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class WorkRegimeRepository : TenantRepositoryBase<In_WorkRegime, En_WorkRegime, string>, In_WorkRegimeRepository
    {
        public WorkRegimeRepository(In_HrmDbContext db) : base(db) { }
    }
}
