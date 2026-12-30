// Thêm mới: Service quản lý kỳ công (mở/khóa/đóng) và chặn ghi dữ liệu chấm công/đơn từ khi kỳ công đã khóa (A3).
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class AttendancePeriodService : TenantCrudServiceBase<In_AttendancePeriod, string>, In_AttendancePeriodService
    {
        protected override string CacheScope => "hrm:attendance-periods";

        public AttendancePeriodService(In_AttendancePeriodRepository repo, In_CacheService cache) : base(repo, cache) { }

        public async Task LockPeriodAsync(HrmJwtPrincipal principal, string periodId, string? note = null, CancellationToken ct = default)
        {
            var scope = ResolveAllowedCompanies(principal);
            In_AttendancePeriod? period = await _repo.GetByIdAsync(periodId, scope, ct: ct).ConfigureAwait(false);
            if (period is null)
                throw new HrmBusinessException("Không tìm thấy kỳ công.", 404, "PERIOD_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ khóa kỳ công của công ty con (403).
            HrmTenantGuard.EnsureWritable(period.CompanyId, "Không tìm thấy kỳ công.", "PERIOD_NOT_FOUND");
            if (string.Equals(period.Status, "Closed", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Kỳ công đã đóng vĩnh viễn, không thể thay đổi.", 409, "PERIOD_CLOSED");

            period.Status = "Locked";
            period.LockedBy = principal.EmployeeId ?? principal.Username;
            period.LockedAt = DateTime.Now;
            period.LockNote = note;
            period.UpdateBy = period.LockedBy;
            period.UpdateTime = DateTime.Now;
            await _repo.UpdateAsync(period, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
        }

        public async Task UnlockPeriodAsync(HrmJwtPrincipal principal, string periodId, CancellationToken ct = default)
        {
            var scope = ResolveAllowedCompanies(principal);
            In_AttendancePeriod? period = await _repo.GetByIdAsync(periodId, scope, ct: ct).ConfigureAwait(false);
            if (period is null)
                throw new HrmBusinessException("Không tìm thấy kỳ công.", 404, "PERIOD_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ mở khóa kỳ công của công ty con (403).
            HrmTenantGuard.EnsureWritable(period.CompanyId, "Không tìm thấy kỳ công.", "PERIOD_NOT_FOUND");
            if (string.Equals(period.Status, "Closed", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Kỳ công đã đóng vĩnh viễn, không thể mở khóa.", 409, "PERIOD_CLOSED");

            period.Status = "Open";
            period.UpdateBy = principal.EmployeeId ?? principal.Username;
            period.UpdateTime = DateTime.Now;
            await _repo.UpdateAsync(period, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
        }

        public async Task ClosePeriodAsync(HrmJwtPrincipal principal, string periodId, string? note = null, CancellationToken ct = default)
        {
            var scope = ResolveAllowedCompanies(principal);
            In_AttendancePeriod? period = await _repo.GetByIdAsync(periodId, scope, ct: ct).ConfigureAwait(false);
            if (period is null)
                throw new HrmBusinessException("Không tìm thấy kỳ công.", 404, "PERIOD_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ đóng kỳ công của công ty con (403).
            HrmTenantGuard.EnsureWritable(period.CompanyId, "Không tìm thấy kỳ công.", "PERIOD_NOT_FOUND");

            period.Status = "Closed";
            period.LockedBy ??= principal.EmployeeId ?? principal.Username;
            period.LockedAt ??= DateTime.Now;
            period.LockNote = note ?? period.LockNote;
            period.UpdateBy = principal.EmployeeId ?? principal.Username;
            period.UpdateTime = DateTime.Now;
            await _repo.UpdateAsync(period, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
        }

        public async Task EnsurePeriodUnlockedAsync(HrmJwtPrincipal principal, DateTime workDate, CancellationToken ct = default)
        {
            DateTime day = workDate.Date;
            var filter = new SqlQueryFilter { PageIndex = 1, PageSize = 100 };
            filter.LessThanOrEqual[nameof(En_AttendancePeriod.FromDate)] = day;
            filter.GreaterThanOrEqual[nameof(En_AttendancePeriod.ToDate)] = day;

            var page = await _repo.GetPagedAsync(filter, new[] { principal.ActiveCompanyId }, ct).ConfigureAwait(false);
            In_AttendancePeriod? locked = page.Items.FirstOrDefault(p =>
                p.FromDate.Date <= day && day <= p.ToDate.Date && (
                string.Equals(p.Status, "Locked", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Status, "Closed", StringComparison.OrdinalIgnoreCase)));

            if (locked is not null)
                throw new HrmBusinessException(
                    $"Kỳ công '{locked.PeriodName}' ({locked.Id}) đã ở trạng thái {locked.Status}, không thể ghi nhận hoặc chỉnh sửa dữ liệu chấm công/đơn từ.",
                    409,
                    "ATTENDANCE_PERIOD_LOCKED");
        }
    }
}
