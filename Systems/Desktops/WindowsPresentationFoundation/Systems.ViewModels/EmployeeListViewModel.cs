// Thêm mới: ViewModel màn hình 02.1 Danh sách nhân sự — tìm kiếm, lọc theo phòng ban/trạng thái, phân trang, xuất CSV và mở chi tiết/lý lịch.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel điều phối màn hình 02.1 Danh sách nhân sự kết nối API thật.
    /// </summary>
    public sealed class EmployeeListViewModel : OnChanged, In_EmployeeListViewModel
    {
        private const int PageSize = 10;
        private readonly In_HrmApiClient _apiClient;
        // Thêm mới: Đọc công ty đang làm việc để nhận biết dòng nhân sự thuộc công ty con (chỉ xem, ẩn nút Xóa).
        private readonly In_HrmSessionStore? _session;
        // Thêm mới: Dịch vụ Toast thay thế InfoBar trên màn hình 02.1 Danh sách nhân sự.
        private readonly In_ToastService _toast;
        // Thêm mới: Dịch vụ chọn vị trí lưu tệp xuất, cho phép thay bằng dịch vụ giả khi kiểm thử.
        private readonly In_FileDialogService _fileDialog;
        private readonly List<En_EmployeeProfile> _allFiltered = new();

        private bool _isLoading;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private string _searchKeyword = string.Empty;
        // Sửa: Mặc định lọc "Tất cả phòng ban" để ComboBox phòng ban có mục được chọn và hiện chữ ngay khi mở trang.
        private string? _selectedDepartmentId = "__ALL__";
        private string _selectedStatusFilter = "Tất cả";
        private int _currentPage = 1;
        private int _totalPages = 1;
        private int _totalCount;
        private bool _canCreate = true;
        private bool _canUpdate = true;
        private bool _canDelete = true;
        private En_EmployeeProfile? _selectedEmployee;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        public string SearchKeyword { get => _searchKeyword; set => SetProperty(ref _searchKeyword, value); }

        public string? SelectedDepartmentId
        {
            get => _selectedDepartmentId;
            set
            {
                if (SetProperty(ref _selectedDepartmentId, value))
                    _ = LoadAsync();
            }
        }

        public string SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set
            {
                if (SetProperty(ref _selectedStatusFilter, value))
                {
                    _currentPage = 1;
                    ApplyClientFilterAndPaging();
                }
            }
        }

        public int CurrentPage { get => _currentPage; private set { SetProperty(ref _currentPage, value); OnPropertyChanged(nameof(PagingSummary)); } }
        public int TotalPages { get => _totalPages; private set { SetProperty(ref _totalPages, value); OnPropertyChanged(nameof(PagingSummary)); } }
        public int TotalCount { get => _totalCount; private set { SetProperty(ref _totalCount, value); OnPropertyChanged(nameof(PagingSummary)); } }
        public string PagingSummary => $"Trang {CurrentPage}/{TotalPages} — Tổng {TotalCount} nhân sự";
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public bool CanUpdate { get => _canUpdate; private set => SetProperty(ref _canUpdate, value); }
        public bool CanDelete { get => _canDelete; private set => SetProperty(ref _canDelete, value); }
        // Thêm mới: Mã công ty đang làm việc của phiên hiện tại để ẩn thao tác ghi trên dữ liệu công ty con.
        public string ActiveCompanyId => _session?.ActiveCompanyId ?? string.Empty;
        public En_EmployeeProfile? SelectedEmployee { get => _selectedEmployee; set => SetProperty(ref _selectedEmployee, value); }

        public ObservableCollection<En_Department> Departments { get; } = new();
        public ObservableCollection<string> StatusFilterOptions { get; } = new() { "Tất cả", "Active", "Probation", "Resigned" };
        public ObservableCollection<En_EmployeeProfile> PagedEmployees { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand AddEmployeeCommand { get; }
        public ICommand OpenDetailCommand { get; }
        public ICommand OpenResumeCommand { get; }
        public ICommand DeleteEmployeeCommand { get; }
        public ICommand ExportCsvCommand { get; }
        public ICommand PrevPageCommand { get; }
        public ICommand NextPageCommand { get; }

        // Sự kiện điều hướng sang màn hình 02.2 / 02.3 do MainShellViewModel lắng nghe.
        public event Action? AddEmployeeRequested;
        public event Action<string>? OpenDetailRequested;
        public event Action<string>? OpenResumeRequested;

        private List<En_EmployeeProfile> _rawEmployees = new();

        // Sửa: Bổ sung dịch vụ chọn nơi lưu tệp; giữ tương thích các lời gọi cũ bằng giá trị mặc định.
        public EmployeeListViewModel(In_HrmApiClient apiClient, In_HrmSessionStore? session = null, In_ToastService? toastService = null, In_FileDialogService? fileDialogService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _toast = toastService ?? ToastService.Default;
            // Thêm mới: Dùng dịch vụ được đăng ký trong DI hoặc dịch vụ WPF mặc định.
            _fileDialog = fileDialogService ?? new Systems.ViewModels.Services.FileDialogService();
            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            SearchCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            AddEmployeeCommand = new RelayCommand<object>(_ => { if (CanCreate) AddEmployeeRequested?.Invoke(); });
            OpenDetailCommand = new RelayCommand<object>(p =>
            {
                string? id = (p as En_EmployeeProfile)?.IdEmployee ?? p as string ?? SelectedEmployee?.IdEmployee;
                if (!string.IsNullOrWhiteSpace(id)) OpenDetailRequested?.Invoke(id);
            });
            OpenResumeCommand = new RelayCommand<object>(p =>
            {
                string? id = (p as En_EmployeeProfile)?.IdEmployee ?? p as string ?? SelectedEmployee?.IdEmployee;
                if (!string.IsNullOrWhiteSpace(id)) OpenResumeRequested?.Invoke(id);
            });
            DeleteEmployeeCommand = new RelayCommand<object>(p =>
            {
                if (!CanDelete) return;
                string? id = (p as En_EmployeeProfile)?.IdEmployee ?? p as string ?? SelectedEmployee?.IdEmployee;
                if (!string.IsNullOrWhiteSpace(id)) _ = DeleteAsync(id);
            });
            ExportCsvCommand = new RelayCommand<object>(_ => ExportCsv());
            PrevPageCommand = new RelayCommand<object>(_ => { if (CurrentPage > 1) { CurrentPage--; ApplyClientFilterAndPaging(); } });
            NextPageCommand = new RelayCommand<object>(_ => { if (CurrentPage < TotalPages) { CurrentPage++; ApplyClientFilterAndPaging(); } });
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            if (menuItem is null) return;
            CanCreate = menuItem.CanCreate;
            CanUpdate = menuItem.CanUpdate;
            CanDelete = menuItem.CanDelete;
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            try
            {
                // Sửa: Nạp phòng ban trước để bỏ mã phòng ban của công ty cũ sau khi đổi công ty.
                // Mã cũ không còn trong danh sách làm ComboBox trống chữ và lọc nhân sự về 0 dòng.
                List<En_Department> loadedDepartments = await _apiClient.GetDepartmentsAsync(ct);
                string? keepDepartmentId = string.IsNullOrWhiteSpace(_selectedDepartmentId) ? "__ALL__" : _selectedDepartmentId;
                if (keepDepartmentId != "__ALL__" && !loadedDepartments.Any(d => string.Equals(d.Id, keepDepartmentId, StringComparison.OrdinalIgnoreCase)))
                    keepDepartmentId = "__ALL__";
                _selectedDepartmentId = keepDepartmentId;

                string? deptFilter = string.IsNullOrWhiteSpace(keepDepartmentId) || keepDepartmentId == "__ALL__" ? null : keepDepartmentId;
                List<En_EmployeeProfile> loadedEmployees = await _apiClient.GetEmployeesAsync(deptFilter, SearchKeyword, ct);

                // Sửa: Giữ mã phòng ban đang lọc trước khi xóa danh sách. ComboBox bị xóa ItemsSource sẽ mất SelectedValue,
                // và nếu đẩy null ngược về nguồn thì bộ lọc bị xóa hoặc tải lại vòng lặp, còn ô chọn thì trống chữ.
                Departments.Clear();
                Departments.Add(new En_Department { Id = "__ALL__", DisplayName = "Tất cả phòng ban" });
                foreach (En_Department d in loadedDepartments)
                    Departments.Add(d);
                _selectedDepartmentId = keepDepartmentId;
                OnPropertyChanged(nameof(SelectedDepartmentId));

                // Thêm mới: Thông báo cập nhật ActiveCompanyId mỗi lần tải lại danh sách để nút Xóa/nhãn Chỉ xem luôn khớp phiên hiện tại.
                OnPropertyChanged(nameof(ActiveCompanyId));
                _rawEmployees = loadedEmployees;
                CurrentPage = 1;
                ApplyClientFilterAndPaging();
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải danh sách nhân sự: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DeleteAsync(string employeeId)
        {
            try
            {
                IsLoading = true;
                await _apiClient.DeleteEmployeeAsync(employeeId);
                ShowStatus($"Đã xóa mềm nhân sự '{employeeId}'.", isError: false);
                IsLoading = false;
                await LoadAsync();
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể xóa nhân sự '{employeeId}': {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ApplyClientFilterAndPaging()
        {
            _allFiltered.Clear();
            foreach (En_EmployeeProfile e in _rawEmployees)
            {
                if (!string.Equals(SelectedStatusFilter, "Tất cả", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(e.EmploymentStatus, SelectedStatusFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                _allFiltered.Add(e);
            }

            TotalCount = _allFiltered.Count;
            TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
            if (CurrentPage > TotalPages) CurrentPage = TotalPages;

            PagedEmployees.Clear();
            foreach (En_EmployeeProfile e in _allFiltered.Skip((CurrentPage - 1) * PageSize).Take(PageSize))
                PagedEmployees.Add(e);
        }

        private void ExportCsv()
        {
            try
            {
                // Sửa: Bỏ vị trí lưu cố định trong thư mục tạm; cho người dùng chọn nơi lưu, hủy thì không xuất.
                string fileName = $"DanhSachNhanSu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
                string? outPath = _fileDialog.ShowSaveFileDialog(fileName, "Tệp CSV (*.csv)|*.csv", ".csv", "Lưu danh sách nhân sự");
                if (string.IsNullOrWhiteSpace(outPath)) return;
                StringBuilder sb = new();
                sb.AppendLine("MaNV,HoTen,PhongBan,ChucVu,DienThoai,EmailCongViec,CongTy,TrangThai");
                foreach (En_EmployeeProfile e in _allFiltered)
                {
                    sb.AppendLine(string.Join(",",
                        Csv(e.IdEmployee), Csv(e.DisplayName), Csv(e.DepartmentName), Csv(e.PositionName),
                        Csv(e.PersonalPhone ?? e.WorkPhone), Csv(e.WorkEmail ?? e.PersonalEmail), Csv(e.CompanyId), Csv(e.EmploymentStatus)));
                }
                File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                ShowStatus($"Đã xuất {_allFiltered.Count} nhân sự ra tệp CSV: {outPath}", isError: false);
            }
            catch (Exception ex)
            {
                ShowStatus($"Xuất CSV thất bại: {ex.Message}", isError: true);
            }
        }

        private static string Csv(string? value)
        {
            string s = value ?? string.Empty;
            bool needsQuote = s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            return needsQuote ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusMessage = message;
            IsErrorStatus = isError;
            HasStatusMessage = true;
            // Thay đổi: Hiện thông báo thao tác danh sách nhân sự bằng Toast nổi.
            if (isError) _toast.Error(message, "Hồ sơ nhân sự");
            else _toast.Success(message, "Hồ sơ nhân sự");
        }
    }
}
