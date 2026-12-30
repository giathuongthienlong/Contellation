// Thêm mới: Service đơn từ chấm công hợp nhất mở rộng (kiểm tra khóa kỳ công và tự động trừ phép năm khi duyệt đơn LEAVE) (A2 + A3 + A5).
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class AttendanceRequestService : TenantCrudServiceBase<In_AttendanceRequest, long>, In_AttendanceRequestService
    {
        private readonly In_AttendancePeriodService _periodService;
        private readonly In_EmployeeLeaveBalanceService _leaveBalanceService;
        protected override string CacheScope => "hrm:attendance-requests";

        public AttendanceRequestService(
            In_AttendanceRequestRepository repo,
            In_AttendancePeriodService periodService,
            In_EmployeeLeaveBalanceService leaveBalanceService,
            In_CacheService cache) : base(repo, cache)
        {
            _periodService = periodService;
            _leaveBalanceService = leaveBalanceService;
        }

        public async Task<long> SubmitRequestAsync(HrmJwtPrincipal principal, In_AttendanceRequest request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (request.ToDateTime < request.FromDateTime)
                throw new HrmBusinessException("Thời điểm kết thúc không được nhỏ hơn thời điểm bắt đầu.", 400, "INVALID_DATE_RANGE");

            // Chặn tạo đơn nếu kỳ công chứa ngày phát sinh đã bị khóa hoặc đóng.
            await _periodService.EnsurePeriodUnlockedAsync(principal, request.FromDateTime, ct).ConfigureAwait(false);

            request.CompanyId = principal.ActiveCompanyId;
            request.Status = "Pending";
            request.CreateTime = DateTime.Now;
            request.IsDeleted = false;
            long id = await _repo.InsertAndGetIdentityAsync(request, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return id;
        }

        public async Task ApproveRequestAsync(HrmJwtPrincipal principal, long requestId, bool approve, string? note = null, CancellationToken ct = default)
        {
            var scope = ResolveAllowedCompanies(principal);
            In_AttendanceRequest? req = await _repo.GetByIdAsync(requestId, scope, ct: ct).ConfigureAwait(false);
            if (req is null)
                throw new HrmBusinessException("Không tìm thấy đơn từ chấm công.", 404, "REQUEST_NOT_FOUND");
            // Thêm mới: Chặn công ty mẹ duyệt hoặc từ chối đơn từ của công ty con (403).
            HrmTenantGuard.EnsureWritable(req.CompanyId, "Không tìm thấy đơn từ chấm công.", "REQUEST_NOT_FOUND");
            if (!string.Equals(req.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                throw new HrmBusinessException("Đơn từ đã được xử lý trước đó.", 409, "REQUEST_ALREADY_PROCESSED");

            await _periodService.EnsurePeriodUnlockedAsync(principal, req.FromDateTime, ct).ConfigureAwait(false);

            // Nếu là đơn nghỉ phép (LEAVE) được duyệt thì tự động trừ số dư phép năm của nhân viên.
            if (approve && string.Equals(req.RequestType, "LEAVE", StringComparison.OrdinalIgnoreCase) && req.TotalDays > 0)
            {
                string leaveTypeId = string.IsNullOrWhiteSpace(req.LeaveTypeId) ? "AL" : req.LeaveTypeId;
                await _leaveBalanceService.ConsumeLeaveAsync(principal, req.IdEmployee, leaveTypeId, req.FromDateTime.Year, req.TotalDays, ct).ConfigureAwait(false);
            }

            req.Status = approve ? "Approved" : "Rejected";
            req.ApprovedBy = principal.EmployeeId ?? principal.Username;
            req.ApprovedAt = DateTime.Now;
            req.ApprovalNote = note;
            req.UpdateBy = req.ApprovedBy;
            req.UpdateTime = DateTime.Now;
            await _repo.UpdateAsync(req, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
        }
    }
}
