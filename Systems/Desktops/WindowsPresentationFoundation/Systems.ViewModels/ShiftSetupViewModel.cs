// Thêm mới: ViewModel màn hình 03.1 Cấu hình Ca làm việc (Hành chính, Part-time, Ca gãy kèm nhiều khung giờ) và Chế độ công.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.HRM;
using DTO.Interfaces.HRM;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Systems.Interfaces;
using Systems.ViewModels.Models;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel điều phối màn hình 03.1 Cấu hình Ca làm việc.
    /// </summary>
    public sealed class ShiftSetupViewModel : OnChanged, In_ShiftSetupViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        // Thêm mới: Dịch vụ Toast thay thế InfoBar trên màn hình 03.1 Cấu hình ca làm việc.
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private bool _canCreate = true;
        private string? _filterShiftTypeId;
        private En_WorkShift? _selectedShift;

        private string _newShiftCode = string.Empty;
        private string _newShiftName = string.Empty;
        private string? _newShiftTypeId;
        private string _newStartTimeText = "08:00";
        private string _newEndTimeText = "17:30";
        private string _newStandardHoursText = "8";
        private string _newWorkDayCreditText = "1";
        private string _newGraceLateText = "15";
        private string _newGraceEarlyText = "15";
        private bool _newIsOvernight;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }

        public string? FilterShiftTypeId
        {
            get => _filterShiftTypeId;
            set
            {
                if (SetProperty(ref _filterShiftTypeId, value))
                    _ = LoadShiftsOnlyAsync();
            }
        }

        public En_WorkShift? SelectedShift { get => _selectedShift; set => SetProperty(ref _selectedShift, value); }

        public string NewShiftCode { get => _newShiftCode; set => SetProperty(ref _newShiftCode, value); }
        public string NewShiftName { get => _newShiftName; set => SetProperty(ref _newShiftName, value); }
        public string? NewShiftTypeId { get => _newShiftTypeId; set => SetProperty(ref _newShiftTypeId, value); }
        public string NewStartTimeText { get => _newStartTimeText; set => SetProperty(ref _newStartTimeText, value); }
        public string NewEndTimeText { get => _newEndTimeText; set => SetProperty(ref _newEndTimeText, value); }
        public string NewStandardHoursText { get => _newStandardHoursText; set => SetProperty(ref _newStandardHoursText, value); }
        public string NewWorkDayCreditText { get => _newWorkDayCreditText; set => SetProperty(ref _newWorkDayCreditText, value); }
        public string NewGraceLateText { get => _newGraceLateText; set => SetProperty(ref _newGraceLateText, value); }
        public string NewGraceEarlyText { get => _newGraceEarlyText; set => SetProperty(ref _newGraceEarlyText, value); }
        public bool NewIsOvernight { get => _newIsOvernight; set => SetProperty(ref _newIsOvernight, value); }

        public ObservableCollection<En_ShiftType> ShiftTypes { get; } = new();
        public ObservableCollection<En_ShiftType> ShiftTypeFilterOptions { get; } = new();
        public ObservableCollection<En_WorkShift> WorkShifts { get; } = new();
        public ObservableCollection<En_WorkRegime> WorkRegimes { get; } = new();
        public ObservableCollection<In_ShiftSegmentDraft> DraftSegments { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand AddSegmentCommand { get; }
        public ICommand RemoveSegmentCommand { get; }
        public ICommand CreateShiftCommand { get; }

        public ShiftSetupViewModel(In_HrmApiClient apiClient, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _toast = toastService ?? ToastService.Default;
            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            AddSegmentCommand = new RelayCommand<object>(_ => AddDraftSegment());
            RemoveSegmentCommand = new RelayCommand<object>(p => RemoveDraftSegment(p as In_ShiftSegmentDraft));
            CreateShiftCommand = new RelayCommand<object>(_ => _ = CreateShiftAsync());

            // Khởi tạo sẵn 2 khung giờ mẫu để người dùng tạo Ca gãy nhanh chóng.
            DraftSegments.Add(new En_ShiftSegmentDraft { SegmentOrder = 1, StartTimeText = "08:00", EndTimeText = "12:00" });
            DraftSegments.Add(new En_ShiftSegmentDraft { SegmentOrder = 2, StartTimeText = "14:00", EndTimeText = "18:00" });
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            if (menuItem is null) return;
            CanCreate = menuItem.CanCreate;
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            IsLoading = true;
            try
            {
                Task<List<En_ShiftType>> typesTask = _apiClient.GetShiftTypesAsync(ct);
                Task<List<En_WorkShift>> shiftsTask = _apiClient.GetWorkShiftsAsync(NormalizeTypeFilter(), ct);
                Task<List<En_WorkRegime>> regimesTask = _apiClient.GetWorkRegimesAsync(ct);
                await Task.WhenAll(typesTask, shiftsTask, regimesTask);

                ShiftTypes.Clear();
                ShiftTypeFilterOptions.Clear();
                ShiftTypeFilterOptions.Add(new En_ShiftType { ShiftTypeId = "__ALL__", DisplayName = "Tất cả loại ca" });
                foreach (En_ShiftType t in typesTask.Result)
                {
                    ShiftTypes.Add(t);
                    ShiftTypeFilterOptions.Add(t);
                }

                if (string.IsNullOrWhiteSpace(NewShiftTypeId) && ShiftTypes.Count > 0)
                    NewShiftTypeId = ShiftTypes[0].ShiftTypeId;

                WorkShifts.Clear();
                foreach (En_WorkShift s in shiftsTask.Result) WorkShifts.Add(s);

                WorkRegimes.Clear();
                foreach (En_WorkRegime r in regimesTask.Result) WorkRegimes.Add(r);
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải danh mục ca làm việc: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadShiftsOnlyAsync()
        {
            try
            {
                List<En_WorkShift> list = await _apiClient.GetWorkShiftsAsync(NormalizeTypeFilter());
                WorkShifts.Clear();
                foreach (En_WorkShift s in list) WorkShifts.Add(s);
            }
            catch (Exception ex)
            {
                ShowStatus($"Lỗi lọc danh sách ca: {ex.Message}", isError: true);
            }
        }

        private void AddDraftSegment()
        {
            if (DraftSegments.Count >= 4)
            {
                ShowStatus("Một ca làm việc tối đa 4 khung giờ theo ràng buộc cơ sở dữ liệu.", isError: true);
                return;
            }
            byte nextOrder = (byte)(DraftSegments.Count + 1);
            DraftSegments.Add(new En_ShiftSegmentDraft { SegmentOrder = nextOrder, StartTimeText = "18:00", EndTimeText = "21:00" });
        }

        private void RemoveDraftSegment(In_ShiftSegmentDraft? seg)
        {
            if (seg is null) return;
            DraftSegments.Remove(seg);
            byte order = 1;
            foreach (In_ShiftSegmentDraft s in DraftSegments) s.SegmentOrder = order++;
        }

        private async Task CreateShiftAsync()
        {
            if (!CanCreate) return;
            if (string.IsNullOrWhiteSpace(NewShiftCode) || string.IsNullOrWhiteSpace(NewShiftName) || string.IsNullOrWhiteSpace(NewShiftTypeId))
            {
                ShowStatus("Vui lòng nhập Mã ca, Tên ca và chọn Loại ca.", isError: true);
                return;
            }
            if (!TimeSpan.TryParse(NewStartTimeText, out TimeSpan start) || !TimeSpan.TryParse(NewEndTimeText, out TimeSpan end))
            {
                ShowStatus("Giờ bắt đầu / kết thúc không hợp lệ (định dạng HH:mm).", isError: true);
                return;
            }

            IsLoading = true;
            try
            {
                List<In_WorkShiftSegment> segments = new();
                byte order = 1;
                foreach (In_ShiftSegmentDraft d in DraftSegments)
                {
                    if (TimeSpan.TryParse(d.StartTimeText, out TimeSpan segStart) && TimeSpan.TryParse(d.EndTimeText, out TimeSpan segEnd))
                    {
                        segments.Add(new En_WorkShiftSegment
                        {
                            SegmentOrder = order++,
                            StartTime = segStart,
                            EndTime = segEnd,
                            IsOvernight = d.IsOvernight
                        });
                    }
                }

                string code = NewShiftCode.Trim().ToUpperInvariant();
                En_WorkShift shift = new()
                {
                    ShiftId = code.Length > 10 ? code[..10] : code,
                    ShiftCode = code,
                    ShiftName = NewShiftName.Trim(),
                    ShiftTypeId = NewShiftTypeId,
                    StartTime = start,
                    EndTime = end,
                    StandardHours = ParseDecimal(NewStandardHoursText, 8m),
                    WorkDayCredit = ParseDecimal(NewWorkDayCreditText, 1m),
                    GraceLateMinutes = int.TryParse(NewGraceLateText, out int gl) ? gl : 15,
                    GraceEarlyMinutes = int.TryParse(NewGraceEarlyText, out int ge) ? ge : 15,
                    IsOvernight = NewIsOvernight,
                    Segments = segments
                };

                string createdId = await _apiClient.CreateWorkShiftAsync(shift);
                NewShiftCode = string.Empty;
                NewShiftName = string.Empty;
                ShowStatus($"Đã tạo ca làm việc '{createdId}' với {segments.Count} khung giờ thành công.", isError: false);
                await LoadShiftsOnlyAsync();
            }
            catch (Exception ex)
            {
                ShowStatus($"Tạo ca làm việc thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private string? NormalizeTypeFilter()
            => string.IsNullOrWhiteSpace(FilterShiftTypeId) || FilterShiftTypeId == "__ALL__" ? null : FilterShiftTypeId;

        private static decimal ParseDecimal(string text, decimal fallback)
            => decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal d) ? d : fallback;

        private void ShowStatus(string message, bool isError)
        {
            StatusMessage = message;
            IsErrorStatus = isError;
            HasStatusMessage = true;
            // Thay đổi: Hiện thông báo Cấu hình ca làm việc bằng Toast nổi.
            if (isError) _toast.Error(message, "Cấu hình ca làm việc");
            else _toast.Success(message, "Cấu hình ca làm việc");
        }
    }
}
