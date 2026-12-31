// Thêm mới: ViewModel màn hình 03.2 Phân ca nhân sự & Chấm công chi tiết — kiểm tra và hiển thị trạng thái khóa kỳ công.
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
    /// ViewModel điều phối màn hình 03.2 Phân ca &amp; Chấm công chi tiết.
    /// </summary>
    public sealed class ScheduleAttendanceViewModel : OnChanged, In_ScheduleAttendanceViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        // Thêm mới: Dịch vụ Toast thay thế InfoBar trên màn hình 03.2 Phân ca & Chấm công.
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private bool _isCurrentPeriodLocked;
        private string _periodLockBanner = string.Empty;
        private bool _canWrite = true;
        private bool _canApprove = true;
        private int _selectedTabIndex;

        private string? _filterEmployeeId;
        // Sửa: Đổi FromDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _fromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        // Sửa: Đổi ToDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _toDate = DateTime.Today.AddDays(7);

        private string? _assignEmployeeId;
        private string? _assignShiftId;
        // Sửa: Đổi AssignWorkDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _assignWorkDate = DateTime.Today;
        private bool _assignIsDayOff;
        private string _assignNote = string.Empty;
        private En_AttendancePeriod? _selectedPeriod;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        public bool IsCurrentPeriodLocked { get => _isCurrentPeriodLocked; private set => SetProperty(ref _isCurrentPeriodLocked, value); }
        public string PeriodLockBanner { get => _periodLockBanner; private set => SetProperty(ref _periodLockBanner, value); }
        public bool CanWrite { get => _canWrite; private set => SetProperty(ref _canWrite, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        public int SelectedTabIndex { get => _selectedTabIndex; set => SetProperty(ref _selectedTabIndex, value); }

        public string? FilterEmployeeId { get => _filterEmployeeId; set => SetProperty(ref _filterEmployeeId, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay FromDateText bằng FromDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? FromDate { get => _fromDate; set => SetProperty(ref _fromDate, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay ToDateText bằng ToDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? ToDate { get => _toDate; set => SetProperty(ref _toDate, value); }

        public string? AssignEmployeeId { get => _assignEmployeeId; set => SetProperty(ref _assignEmployeeId, value); }
        public string? AssignShiftId { get => _assignShiftId; set => SetProperty(ref _assignShiftId, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay AssignWorkDateText bằng AssignWorkDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? AssignWorkDate
        {
            get => _assignWorkDate;
            set
            {
                if (SetProperty(ref _assignWorkDate, value))
                    EvaluatePeriodLockState();
            }
        }
        public bool AssignIsDayOff { get => _assignIsDayOff; set => SetProperty(ref _assignIsDayOff, value); }
        public string AssignNote { get => _assignNote; set => SetProperty(ref _assignNote, value); }
        public En_AttendancePeriod? SelectedPeriod { get => _selectedPeriod; set => SetProperty(ref _selectedPeriod, value); }

        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<En_WorkShift> Shifts { get; } = new();
        public ObservableCollection<En_AttendancePeriod> Periods { get; } = new();
        public ObservableCollection<En_EmployeeShiftSchedule> Schedules { get; } = new();
        public ObservableCollection<En_AttendanceDetail> AttendanceRows { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand AssignScheduleCommand { get; }
        public ICommand CheckInCommand { get; }
        public ICommand CheckOutCommand { get; }
        public ICommand LockPeriodCommand { get; }
        public ICommand UnlockPeriodCommand { get; }

        public ScheduleAttendanceViewModel(In_HrmApiClient apiClient, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _toast = toastService ?? ToastService.Default;
            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            AssignScheduleCommand = new RelayCommand<object>(_ => _ = AssignScheduleAsync());
            CheckInCommand = new RelayCommand<object>(_ => _ = CheckInAsync());
            CheckOutCommand = new RelayCommand<object>(_ => _ = CheckOutAsync());
            LockPeriodCommand = new RelayCommand<object>(p => _ = ToggleLockPeriodAsync(p as En_AttendancePeriod ?? SelectedPeriod, lockIt: true));
            UnlockPeriodCommand = new RelayCommand<object>(p => _ = ToggleLockPeriodAsync(p as En_AttendancePeriod ?? SelectedPeriod, lockIt: false));
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            if (menuItem is null) return;
            CanWrite = menuItem.CanCreate || menuItem.CanUpdate;
            CanApprove = menuItem.CanApprove;
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            // Thêm mới: Báo lỗi và không tải dữ liệu khi khoảng ngày lọc bị đảo ngược.
            if (FromDate.HasValue && ToDate.HasValue && FromDate.Value.Date > ToDate.Value.Date)
            {
                ShowStatus("Từ ngày phải trước hoặc bằng đến ngày.", isError: true);
                return;
            }
            IsLoading = true;
            try
            {
                // Sửa: Lọc theo DateTime? từ DatePicker; để trống nghĩa là không giới hạn phía đó.
                DateTime? from = FromDate?.Date;
                DateTime? to = ToDate?.Date;
                string? empFilter = string.IsNullOrWhiteSpace(FilterEmployeeId) || FilterEmployeeId == "__ALL__" ? null : FilterEmployeeId;

                Task<List<En_EmployeeProfile>> empTask = _apiClient.GetEmployeesAsync(null, null, ct);
                Task<List<En_WorkShift>> shiftTask = _apiClient.GetWorkShiftsAsync(null, ct);
                Task<List<En_AttendancePeriod>> perTask = _apiClient.GetAttendancePeriodsAsync(DateTime.Today.Year, ct);
                Task<List<En_EmployeeShiftSchedule>> schedTask = _apiClient.GetSchedulesAsync(empFilter, from, to, ct);
                Task<List<En_AttendanceDetail>> attTask = _apiClient.GetAttendanceDetailsAsync(empFilter, from, to, ct);
                await Task.WhenAll(empTask, shiftTask, perTask, schedTask, attTask);

                // Sửa: Giữ lựa chọn nhân viên, ca và kỳ công trước khi xóa ItemsSource để ComboBox hiện lại chữ sau khi làm mới.
                string? keepEmployeeId = AssignEmployeeId;
                string? keepShiftId = AssignShiftId;
                En_AttendancePeriod? keepPeriod = SelectedPeriod;
                Employees.Clear();
                foreach (En_EmployeeProfile e in empTask.Result) Employees.Add(e);
                // Sửa: Nếu nhân viên đang chọn không thuộc công ty vừa chuyển sang thì chọn nhân viên đầu danh sách mới, tránh ComboBox trống chữ.
                if ((string.IsNullOrWhiteSpace(keepEmployeeId) || !Employees.Any(e => string.Equals(e.IdEmployee, keepEmployeeId, StringComparison.OrdinalIgnoreCase))) && Employees.Count > 0)
                    keepEmployeeId = Employees[0].IdEmployee;
                else if (!string.IsNullOrWhiteSpace(keepEmployeeId) && !Employees.Any(e => string.Equals(e.IdEmployee, keepEmployeeId, StringComparison.OrdinalIgnoreCase)))
                    keepEmployeeId = null;
                _assignEmployeeId = keepEmployeeId;
                OnPropertyChanged(nameof(AssignEmployeeId));

                Shifts.Clear();
                foreach (En_WorkShift sh in shiftTask.Result) Shifts.Add(sh);
                // Sửa: Nếu ca đang chọn không còn trong danh sách ca của công ty hiện tại thì chọn ca đầu tiên.
                if ((string.IsNullOrWhiteSpace(keepShiftId) || !Shifts.Any(sh => string.Equals(sh.ShiftId, keepShiftId, StringComparison.OrdinalIgnoreCase))) && Shifts.Count > 0)
                    keepShiftId = Shifts[0].ShiftId;
                else if (!string.IsNullOrWhiteSpace(keepShiftId) && !Shifts.Any(sh => string.Equals(sh.ShiftId, keepShiftId, StringComparison.OrdinalIgnoreCase)))
                    keepShiftId = null;
                _assignShiftId = keepShiftId;
                OnPropertyChanged(nameof(AssignShiftId));

                Periods.Clear();
                foreach (En_AttendancePeriod p in perTask.Result) Periods.Add(p);
                if (keepPeriod is not null)
                    keepPeriod = Periods.FirstOrDefault(p => string.Equals(p.Id, keepPeriod.Id, StringComparison.OrdinalIgnoreCase)) ?? keepPeriod;
                if (keepPeriod is null && Periods.Count > 0)
                    keepPeriod = Periods[0];
                _selectedPeriod = keepPeriod;
                OnPropertyChanged(nameof(SelectedPeriod));

                Schedules.Clear();
                foreach (En_EmployeeShiftSchedule sc in schedTask.Result) Schedules.Add(sc);

                AttendanceRows.Clear();
                foreach (En_AttendanceDetail a in attTask.Result) AttendanceRows.Add(a);

                EvaluatePeriodLockState();
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải dữ liệu phân ca & chấm công: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void EvaluatePeriodLockState()
        {
            // Sửa: Kiểm tra khóa kỳ công theo ngày đã chọn trên DatePicker.
            DateTime target = AssignWorkDate?.Date ?? DateTime.Today;
            En_AttendancePeriod? locked = Periods.FirstOrDefault(p =>
                p.FromDate.Date <= target.Date && target.Date <= p.ToDate.Date &&
                (string.Equals(p.Status, "Locked", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(p.Status, "Closed", StringComparison.OrdinalIgnoreCase)));

            IsCurrentPeriodLocked = locked is not null;
            PeriodLockBanner = locked is not null
                ? $"Kỳ công '{locked.PeriodName}' ({locked.Id}) đang ở trạng thái {locked.Status}. Mọi thao tác gán ca và chấm công trong kỳ này bị chặn."
                : string.Empty;
        }

        private async Task AssignScheduleAsync()
        {
            if (!CanWrite) return;
            if (string.IsNullOrWhiteSpace(AssignEmployeeId) || string.IsNullOrWhiteSpace(AssignShiftId))
            {
                ShowStatus("Vui lòng chọn nhân sự và ca làm việc.", isError: true);
                return;
            }
            // Sửa: Lấy ngày làm việc từ DatePicker và báo lỗi nếu người dùng đã xóa ngày.
            if (!AssignWorkDate.HasValue) { ShowStatus("Vui lòng chọn ngày làm việc.", isError: true); return; }
            DateTime workDate = AssignWorkDate.Value.Date;
            IsLoading = true;
            try
            {
                En_EmployeeShiftSchedule req = new()
                {
                    IdEmployee = AssignEmployeeId,
                    ShiftId = AssignShiftId,
                    WorkDate = workDate,
                    IsDayOff = AssignIsDayOff,
                    Note = string.IsNullOrWhiteSpace(AssignNote) ? null : AssignNote.Trim()
                };
                long id = await _apiClient.CreateScheduleAsync(req);
                AssignNote = string.Empty;
                ShowStatus($"Đã phân ca '{AssignShiftId}' cho '{AssignEmployeeId}' ngày {workDate:dd/MM/yyyy} (Mã #{id}).", isError: false);
                IsLoading = false;
                await LoadAsync();
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể phân ca: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task CheckInAsync()
        {
            if (!CanWrite || string.IsNullOrWhiteSpace(AssignEmployeeId) || string.IsNullOrWhiteSpace(AssignShiftId)) return;
            // Sửa: Lấy ngày làm việc từ DatePicker và báo lỗi nếu người dùng đã xóa ngày.
            if (!AssignWorkDate.HasValue) { ShowStatus("Vui lòng chọn ngày làm việc.", isError: true); return; }
            DateTime workDate = AssignWorkDate.Value.Date;
            try
            {
                En_AttendanceCheckRequest req = new()
                {
                    IdEmployee = AssignEmployeeId,
                    ShiftId = AssignShiftId,
                    WorkDate = workDate,
                    CheckInMethod = "Manual",
                    Note = string.IsNullOrWhiteSpace(AssignNote) ? "Chấm công từ WPF" : AssignNote.Trim()
                };
                long id = await _apiClient.CheckInAsync(req);
                ShowStatus($"Đã ghi nhận Check-in cho '{AssignEmployeeId}' (Mã #{id}).", isError: false);
                await LoadAsync();
            }
            catch (Exception ex) { ShowStatus($"Check-in thất bại: {ex.Message}", isError: true); }
        }

        private async Task CheckOutAsync()
        {
            if (!CanWrite || string.IsNullOrWhiteSpace(AssignEmployeeId) || string.IsNullOrWhiteSpace(AssignShiftId)) return;
            // Sửa: Lấy ngày làm việc từ DatePicker và báo lỗi nếu người dùng đã xóa ngày.
            if (!AssignWorkDate.HasValue) { ShowStatus("Vui lòng chọn ngày làm việc.", isError: true); return; }
            DateTime workDate = AssignWorkDate.Value.Date;
            try
            {
                En_AttendanceCheckRequest req = new()
                {
                    IdEmployee = AssignEmployeeId,
                    ShiftId = AssignShiftId,
                    WorkDate = workDate,
                    CheckInMethod = "Manual",
                    Note = string.IsNullOrWhiteSpace(AssignNote) ? "Check-out từ WPF" : AssignNote.Trim()
                };
                await _apiClient.CheckOutAsync(req);
                ShowStatus($"Đã ghi nhận Check-out cho '{AssignEmployeeId}'.", isError: false);
                await LoadAsync();
            }
            catch (Exception ex) { ShowStatus($"Check-out thất bại: {ex.Message}", isError: true); }
        }

        private async Task ToggleLockPeriodAsync(En_AttendancePeriod? period, bool lockIt)
        {
            if (!CanApprove || period is null) return;
            try
            {
                if (lockIt)
                {
                    await _apiClient.LockAttendancePeriodAsync(period.Id, "Khóa kỳ công từ màn hình 03.2 WPF");
                    ShowStatus($"Đã khóa kỳ công '{period.PeriodName}' ({period.Id}).", isError: false);
                }
                else
                {
                    await _apiClient.UnlockAttendancePeriodAsync(period.Id);
                    ShowStatus($"Đã mở khóa kỳ công '{period.PeriodName}' ({period.Id}).", isError: false);
                }
                await LoadAsync();
            }
            catch (Exception ex) { ShowStatus($"Không thể đổi trạng thái kỳ công: {ex.Message}", isError: true); }
        }

        // Đã xóa TryParseDate: các trường ngày nay là DateTime? nên không còn phân tích chuỗi.

        private void ShowStatus(string message, bool isError)
        {
            StatusMessage = message;
            IsErrorStatus = isError;
            HasStatusMessage = true;
            // Thay đổi: Hiện thông báo Phân ca & Chấm công bằng Toast nổi.
            if (isError) _toast.Error(message, "Phân ca & Chấm công");
            else _toast.Success(message, "Phân ca & Chấm công");
        }
    }
}
