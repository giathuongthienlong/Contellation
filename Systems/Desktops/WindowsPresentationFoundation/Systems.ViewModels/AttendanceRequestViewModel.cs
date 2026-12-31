// Thêm mới: ViewModel màn hình 03.3 Đơn từ chấm công (Nghỉ phép, OT, Đi muộn, Về sớm, WFH, Công tác, Xác nhận công...) và Số dư phép năm.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel điều phối màn hình 03.3 Đơn từ &amp; Phép năm.
    /// </summary>
    public sealed class AttendanceRequestViewModel : OnChanged, In_AttendanceRequestViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        // Thêm mới: Đọc công ty đang làm việc để ẩn nút Duyệt/Từ chối cho đơn từ thuộc công ty con.
        private readonly In_HrmSessionStore? _session;
        // Thêm mới: Dịch vụ Toast thay thế InfoBar trên màn hình 03.3 Đơn từ chấm công.
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private bool _canCreate = true;
        private bool _canApprove = true;

        private string _filterRequestType = "Tất cả";
        private string _filterStatus = "Tất cả";

        private string? _newEmployeeId;
        private string _newRequestType = "LEAVE";
        private string _newLeaveTypeId = "LV_AL";
        // Sửa: Đổi NewFromDateTimeText từ chuỗi sang DateTime? để liên kết trực tiếp với DateTimePicker.
        private DateTime? _newFromDateTime = DateTime.Today.AddHours(8);
        // Sửa: Đổi NewToDateTimeText từ chuỗi sang DateTime? để liên kết trực tiếp với DateTimePicker.
        private DateTime? _newToDateTime = DateTime.Today.AddHours(17).AddMinutes(30);
        private string _newDurationHoursText = "8";
        private string _newTotalDaysText = "1";
        private string _newLocation = string.Empty;
        private string _newReason = string.Empty;
        private string _approvalNote = string.Empty;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        // Thêm mới: Mã công ty đang làm việc của phiên hiện tại để phân biệt đơn từ công ty mẹ và công ty con.
        public string ActiveCompanyId => _session?.ActiveCompanyId ?? string.Empty;

        public string FilterRequestType
        {
            get => _filterRequestType;
            set { if (SetProperty(ref _filterRequestType, value)) _ = LoadRequestsAndBalancesAsync(); }
        }

        public string FilterStatus
        {
            get => _filterStatus;
            set { if (SetProperty(ref _filterStatus, value)) _ = LoadRequestsAndBalancesAsync(); }
        }

        public string? NewEmployeeId { get => _newEmployeeId; set => SetProperty(ref _newEmployeeId, value); }
        public string NewRequestType { get => _newRequestType; set => SetProperty(ref _newRequestType, value); }
        public string NewLeaveTypeId { get => _newLeaveTypeId; set => SetProperty(ref _newLeaveTypeId, value); }
        /// <summary>Giá trị ngày được chọn trên DateTimePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewFromDateTimeText bằng NewFromDateTime kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewFromDateTime { get => _newFromDateTime; set => SetProperty(ref _newFromDateTime, value); }
        /// <summary>Giá trị ngày được chọn trên DateTimePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewToDateTimeText bằng NewToDateTime kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewToDateTime { get => _newToDateTime; set => SetProperty(ref _newToDateTime, value); }
        public string NewDurationHoursText { get => _newDurationHoursText; set => SetProperty(ref _newDurationHoursText, value); }
        public string NewTotalDaysText { get => _newTotalDaysText; set => SetProperty(ref _newTotalDaysText, value); }
        public string NewLocation { get => _newLocation; set => SetProperty(ref _newLocation, value); }
        public string NewReason { get => _newReason; set => SetProperty(ref _newReason, value); }
        public string ApprovalNote { get => _approvalNote; set => SetProperty(ref _approvalNote, value); }

        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<string> RequestTypeOptions { get; } = new()
        {
            // Sửa: Dùng mã loại đơn khớp với API và SQL Server để gửi và lọc đúng đơn làm từ xa, nghỉ luân phiên và tạm hoãn.
            "LEAVE", "OVERTIME", "LATE_ARRIVAL", "EARLY_LEAVE", "ONLINE_WFH",
            "BUSINESS_TRIP", "ATTENDANCE_CONFIRM", "ROTATIONAL_LEAVE", "RESIGNATION", "WORK_SUSPENSION"
        };
        public ObservableCollection<string> FilterRequestTypeOptions { get; } = new()
        {
            // Sửa: Dùng mã loại đơn khớp với API và SQL Server để gửi và lọc đúng đơn làm từ xa, nghỉ luân phiên và tạm hoãn.
            "Tất cả", "LEAVE", "OVERTIME", "LATE_ARRIVAL", "EARLY_LEAVE", "ONLINE_WFH",
            "BUSINESS_TRIP", "ATTENDANCE_CONFIRM", "ROTATIONAL_LEAVE", "RESIGNATION", "WORK_SUSPENSION"
        };
        public ObservableCollection<string> FilterStatusOptions { get; } = new() { "Tất cả", "Pending", "Approved", "Rejected" };
        public ObservableCollection<string> LeaveTypeOptions { get; } = new() { "LV_AL", "LV_SL", "LV_ML", "LV_UL", "LV_WD" };
        public ObservableCollection<En_EmployeeLeaveBalance> LeaveBalances { get; } = new();
        public ObservableCollection<En_AttendanceRequest> Requests { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand SubmitRequestCommand { get; }
        public ICommand ApproveRequestCommand { get; }
        public ICommand RejectRequestCommand { get; }

        public AttendanceRequestViewModel(In_HrmApiClient apiClient, In_HrmSessionStore? session = null, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _toast = toastService ?? ToastService.Default;
            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            SubmitRequestCommand = new RelayCommand<object>(_ => _ = SubmitRequestAsync());
            ApproveRequestCommand = new RelayCommand<object>(p => _ = ProcessDecisionAsync(p as En_AttendanceRequest, approve: true));
            RejectRequestCommand = new RelayCommand<object>(p => _ = ProcessDecisionAsync(p as En_AttendanceRequest, approve: false));
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            if (menuItem is null) return;
            CanCreate = menuItem.CanCreate;
            CanApprove = menuItem.CanApprove;
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            IsLoading = true;
            try
            {
                OnPropertyChanged(nameof(ActiveCompanyId));
                List<En_EmployeeProfile> emps = await _apiClient.GetEmployeesAsync(null, null, ct);
                // Sửa: Nhớ nhân viên đang chọn trước khi nạp lại danh sách, vì xóa ItemsSource làm ComboBox mất chữ đã chọn.
                string? keepEmployeeId = NewEmployeeId;
                Employees.Clear();
                foreach (En_EmployeeProfile e in emps) Employees.Add(e);
                // Sửa: Nếu nhân viên đang chọn không thuộc công ty vừa chuyển sang thì chọn nhân viên đầu danh sách mới.
                if ((string.IsNullOrWhiteSpace(keepEmployeeId) || !Employees.Any(e => string.Equals(e.IdEmployee, keepEmployeeId, StringComparison.OrdinalIgnoreCase))) && Employees.Count > 0)
                    keepEmployeeId = Employees[0].IdEmployee;
                else if (!string.IsNullOrWhiteSpace(keepEmployeeId) && !Employees.Any(e => string.Equals(e.IdEmployee, keepEmployeeId, StringComparison.OrdinalIgnoreCase)))
                    keepEmployeeId = null;
                _newEmployeeId = keepEmployeeId;
                OnPropertyChanged(nameof(NewEmployeeId));

                await LoadRequestsAndBalancesAsync(ct);
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải màn hình đơn từ: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadRequestsAndBalancesAsync(CancellationToken ct = default)
        {
            try
            {
                string? typeFilter = string.Equals(FilterRequestType, "Tất cả", StringComparison.OrdinalIgnoreCase) ? null : FilterRequestType;
                string? statusFilter = string.Equals(FilterStatus, "Tất cả", StringComparison.OrdinalIgnoreCase) ? null : FilterStatus;

                Task<List<En_AttendanceRequest>> reqTask = _apiClient.GetAttendanceRequestsAsync(100, null, typeFilter, statusFilter, ct);
                Task<List<En_EmployeeLeaveBalance>> balTask = _apiClient.GetLeaveBalancesAsync(null, DateTime.Today.Year, ct);
                await Task.WhenAll(reqTask, balTask);

                Requests.Clear();
                foreach (En_AttendanceRequest r in reqTask.Result) Requests.Add(r);

                LeaveBalances.Clear();
                foreach (En_EmployeeLeaveBalance b in balTask.Result) LeaveBalances.Add(b);
            }
            catch (Exception ex)
            {
                ShowStatus($"Lỗi tải danh sách đơn từ / số dư phép năm: {ex.Message}", isError: true);
            }
        }

        private async Task SubmitRequestAsync()
        {
            if (!CanCreate) return;
            if (string.IsNullOrWhiteSpace(NewEmployeeId) || string.IsNullOrWhiteSpace(NewReason))
            {
                ShowStatus("Vui lòng chọn nhân sự và nhập lý do gửi đơn.", isError: true);
                return;
            }
            // Sửa: Dùng DateTime? từ DateTimePicker thay cho việc phân tích chuỗi.
            if (!NewFromDateTime.HasValue || !NewToDateTime.HasValue)
            {
                ShowStatus("Vui lòng chọn đầy đủ thời gian bắt đầu và kết thúc.", isError: true);
                return;
            }
            DateTime fromDt = NewFromDateTime.Value;
            DateTime toDt = NewToDateTime.Value;
            // Thêm mới: Chặn đơn có thời gian kết thúc trước thời gian bắt đầu.
            if (fromDt > toDt)
            {
                ShowStatus("Thời gian bắt đầu phải trước hoặc bằng thời gian kết thúc.", isError: true);
                return;
            }

            IsLoading = true;
            try
            {
                En_AttendanceRequest req = new()
                {
                    IdEmployee = NewEmployeeId,
                    RequestType = NewRequestType,
                    LeaveTypeId = string.Equals(NewRequestType, "LEAVE", StringComparison.OrdinalIgnoreCase) ? NewLeaveTypeId : null,
                    FromDateTime = fromDt,
                    ToDateTime = toDt,
                    DurationHours = ParseDecimal(NewDurationHoursText, 8m),
                    TotalDays = ParseDecimal(NewTotalDaysText, 1m),
                    Location = string.IsNullOrWhiteSpace(NewLocation) ? null : NewLocation.Trim(),
                    Reason = NewReason.Trim(),
                    Status = "Pending"
                };
                long id = await _apiClient.SubmitAttendanceRequestAsync(req);
                NewReason = string.Empty;
                NewLocation = string.Empty;
                ShowStatus($"Đã gửi đơn {NewRequestType} thành công (Mã đơn #{id}).", isError: false);
                await LoadRequestsAndBalancesAsync();
            }
            catch (Exception ex)
            {
                ShowStatus($"Gửi đơn thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ProcessDecisionAsync(En_AttendanceRequest? item, bool approve)
        {
            if (!CanApprove || item is null) return;
            if (!string.Equals(item.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                ShowStatus($"Đơn #{item.Id} đã ở trạng thái {item.Status}.", isError: true);
                return;
            }

            IsLoading = true;
            try
            {
                string note = string.IsNullOrWhiteSpace(ApprovalNote)
                    ? (approve ? "Đã phê duyệt từ WPF" : "Từ chối từ WPF")
                    : ApprovalNote.Trim();
                await _apiClient.ApproveAttendanceRequestAsync(item.Id, approve, note);
                ShowStatus(approve
                    ? $"Đã phê duyệt đơn #{item.Id} ({item.RequestType}) — số dư phép năm đã được cập nhật."
                    : $"Đã từ chối đơn #{item.Id} ({item.RequestType}).", isError: false);
                await LoadRequestsAndBalancesAsync();
            }
            catch (Exception ex)
            {
                ShowStatus($"Xử lý đơn #{item.Id} thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private static decimal ParseDecimal(string text, decimal fallback)
            => decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal d) ? d : fallback;

        private void ShowStatus(string message, bool isError)
        {
            StatusMessage = message;
            IsErrorStatus = isError;
            HasStatusMessage = true;
            // Thay đổi: Hiện thông báo Đơn từ chấm công bằng Toast nổi.
            if (isError) _toast.Error(message, "Đơn từ chấm công");
            else _toast.Success(message, "Đơn từ chấm công");
        }
    }
}
