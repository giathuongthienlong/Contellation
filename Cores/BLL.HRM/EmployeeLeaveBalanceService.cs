// Thêm mới: Service số dư phép năm nhân sự (tự động trừ phép và tính số dư còn lại khi duyệt đơn nghỉ phép) (A5).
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
    public sealed class EmployeeLeaveBalanceService : TenantCrudServiceBase<In_EmployeeLeaveBalance, int>, In_EmployeeLeaveBalanceService
    {
        protected override string CacheScope => "hrm:leave-balances";

        public EmployeeLeaveBalanceService(In_EmployeeLeaveBalanceRepository repo, In_CacheService cache) : base(repo, cache) { }

        public async Task<In_EmployeeLeaveBalance> ConsumeLeaveAsync(
            HrmJwtPrincipal principal,
            string employeeId,
            string leaveTypeId,
            int leaveYear,
            decimal days,
            CancellationToken ct = default)
        {
            if (days <= 0)
                throw new HrmBusinessException("Số ngày nghỉ trừ phép phải lớn hơn 0.", 400, "INVALID_LEAVE_DAYS");

            var scope = ResolveAllowedCompanies(principal);
            var filter = new SqlQueryFilter { PageIndex = 1, PageSize = 5 };
            filter.Equals[nameof(En_EmployeeLeaveBalance.IdEmployee)] = employeeId;
            filter.Equals[nameof(En_EmployeeLeaveBalance.LeaveTypeId)] = leaveTypeId;
            filter.Equals[nameof(En_EmployeeLeaveBalance.LeaveYear)] = leaveYear;

            var page = await _repo.GetPagedAsync(filter, scope, ct).ConfigureAwait(false);
            In_EmployeeLeaveBalance? balance = page.Items.FirstOrDefault();
            if (balance is null)
                throw new HrmBusinessException($"Chưa khởi tạo số dư phép năm {leaveYear} cho nhân viên '{employeeId}'.", 404, "LEAVE_BALANCE_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ trừ phép năm của nhân viên thuộc công ty con (403).
            HrmTenantGuard.EnsureWritable(balance.CompanyId, $"Chưa khởi tạo số dư phép năm {leaveYear} cho nhân viên '{employeeId}'.", "LEAVE_BALANCE_NOT_FOUND");

            decimal available = balance.EntitlementDays + balance.CarriedOverDays - balance.UsedDays;
            if (days > available)
                throw new HrmBusinessException($"Số ngày phép còn lại ({available:0.##}) không đủ để duyệt {days:0.##} ngày nghỉ.", 409, "INSUFFICIENT_LEAVE_BALANCE");

            balance.UsedDays += days;
            balance.RemainingDays = balance.EntitlementDays + balance.CarriedOverDays - balance.UsedDays;
            balance.UpdateBy = principal.EmployeeId ?? principal.Username;
            balance.UpdateTime = DateTime.Now;

            await _repo.UpdateAsync(balance, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return balance;
        }
    }
}
