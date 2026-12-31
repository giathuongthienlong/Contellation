// Thêm mới: Repository lưu bản ghi quẹt chấm công gốc và kiểm tra trùng mã băm bằng In_SqlExecute.
using Contellation.General.Interfaces.Server;
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class AttendanceRawPunchRepository : TenantRepositoryBase<In_AttendanceRawPunch, En_AttendanceRawPunch, long>, In_AttendanceRawPunchRepository
    {
        public AttendanceRawPunchRepository(In_HrmDbContext db) : base(db) { }

        public async Task<bool> ExistsByHashAsync(string companyId, string punchHash, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter();
            filter.Equals[nameof(En_AttendanceRawPunch.CompanyId)] = companyId;
            filter.Equals[nameof(En_AttendanceRawPunch.PunchHash)] = punchHash;
            int cnt = await Sql.CountAsync<En_AttendanceRawPunch>(filter, ct).ConfigureAwait(false);
            return cnt > 0;
        }
    }
}
