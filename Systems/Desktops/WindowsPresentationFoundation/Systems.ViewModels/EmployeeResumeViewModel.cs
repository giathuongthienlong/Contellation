// Thêm mới: ViewModel màn hình 02.3 Lý lịch trích ngang — tổng hợp đầy đủ hồ sơ nhân sự và xuất/in bản tóm tắt.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel điều phối màn hình 02.3 Lý lịch trích ngang nhân sự.
    /// </summary>
    public sealed class EmployeeResumeViewModel : OnChanged, In_EmployeeResumeViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        // Thêm mới: Dịch vụ Toast thay thế InfoBar trên màn hình 02.3 Lý lịch trích ngang.
        private readonly In_ToastService _toast;
        // Thêm mới: Dịch vụ chọn vị trí lưu tệp xuất, cho phép thay bằng dịch vụ giả khi kiểm thử.
        private readonly In_FileDialogService _fileDialog;

        private bool _isLoading;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private En_EmployeeProfile? _profile;
        private En_EmployeeProfile? _selectedEmployeeChoice;
        private bool _suppressSelectionLoad;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        public string CompanyHeader => $"Đơn vị: {_session.AccessibleCompanies.FirstOrDefault(c => c.Id == _session.ActiveCompanyId)?.DisplayName ?? _session.ActiveCompanyId} ({_session.ActiveCompanyId})";

        public En_EmployeeProfile? Profile
        {
            get => _profile;
            private set
            {
                if (SetProperty(ref _profile, value))
                {
                    OnPropertyChanged(nameof(EmployeeInitials));
                    OnPropertyChanged(nameof(GenderDisplay));
                    OnPropertyChanged(nameof(BirthdayDisplay));
                    OnPropertyChanged(nameof(HireDateDisplay));
                    OnPropertyChanged(nameof(CompanyHeader));
                }
            }
        }

        public string EmployeeInitials
        {
            get
            {
                string name = Profile?.DisplayName ?? "NV";
                string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2) return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
                return name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
            }
        }

        public string GenderDisplay => Profile?.Gender == false ? "Nữ" : "Nam";
        public string BirthdayDisplay => Profile?.Birthday?.ToString("dd/MM/yyyy") ?? "—";
        public string HireDateDisplay => Profile?.HireDate?.ToString("dd/MM/yyyy") ?? "—";

        public ObservableCollection<En_EmployeeProfile> EmployeeChoices { get; } = new();

        public En_EmployeeProfile? SelectedEmployeeChoice
        {
            get => _selectedEmployeeChoice;
            set
            {
                if (SetProperty(ref _selectedEmployeeChoice, value) && !_suppressSelectionLoad && value is not null)
                    _ = LoadResumeForEmployeeAsync(value.IdEmployee);
            }
        }

        public ObservableCollection<En_EmployeeAddress> Addresses { get; } = new();
        public ObservableCollection<En_EmployeeContact> Contacts { get; } = new();
        public ObservableCollection<En_EmployeeFamily> FamilyMembers { get; } = new();
        public ObservableCollection<En_EmployeeBankAccount> BankAccounts { get; } = new();
        public ObservableCollection<En_EmploymentContract> Contracts { get; } = new();
        public ObservableCollection<En_EmployeeRequiredDocument> RequiredDocuments { get; } = new();
        public ObservableCollection<En_EmployeeProbationEvaluation> ProbationEvaluations { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand BackToDetailCommand { get; }
        // Thêm mới: Lệnh đóng hộp thoại 02.3 Lý lịch trích ngang.
        public ICommand CloseDialogCommand { get; }
        public ICommand PrintResumeCommand { get; }

        public event Action<string>? BackToDetailRequested;
        // Thêm mới: Sự kiện đóng hộp thoại 02.3 Lý lịch trích ngang.
        public event Action? CloseRequested;

        // Sửa: Bổ sung dịch vụ chọn nơi lưu tệp; giữ tương thích các lời gọi cũ bằng giá trị mặc định.
        public EmployeeResumeViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_ToastService? toastService = null, In_FileDialogService? fileDialogService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _toast = toastService ?? ToastService.Default;
            // Thêm mới: Dùng dịch vụ được đăng ký trong DI hoặc dịch vụ WPF mặc định.
            _fileDialog = fileDialogService ?? new Systems.ViewModels.Services.FileDialogService();
            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync(Profile?.IdEmployee));
            BackToDetailCommand = new RelayCommand<object>(_ => { if (Profile is not null) BackToDetailRequested?.Invoke(Profile.IdEmployee); });
            CloseDialogCommand = new RelayCommand<object>(_ => CloseRequested?.Invoke());
            PrintResumeCommand = new RelayCommand<object>(_ => ExportPrintableResume());
        }

        public async Task LoadAsync(string? employeeId = null, CancellationToken ct = default)
        {
            IsLoading = true;
            HasStatusMessage = false;
            try
            {
                List<En_EmployeeProfile> list = await _apiClient.GetEmployeesAsync(null, null, ct);
                _suppressSelectionLoad = true;
                EmployeeChoices.Clear();
                foreach (En_EmployeeProfile e in list) EmployeeChoices.Add(e);

                En_EmployeeProfile? target = !string.IsNullOrWhiteSpace(employeeId)
                    ? list.FirstOrDefault(e => string.Equals(e.IdEmployee, employeeId, StringComparison.OrdinalIgnoreCase))
                    : list.FirstOrDefault();
                // Sửa: Sau khi đổi công ty, hồ sơ cũ có thể không còn trong danh sách. Chọn nhân viên đầu tiên để ComboBox không bị trống chữ.
                if (target is null && list.Count > 0)
                    target = list[0];
                SelectedEmployeeChoice = target;
                // Sửa: Báo lại lựa chọn sau khi nạp lại danh sách, vì xóa ItemsSource làm ComboBox mất chữ dù SelectedItem không đổi.
                OnPropertyChanged(nameof(SelectedEmployeeChoice));
                _suppressSelectionLoad = false;

                if (target is not null)
                    await LoadResumeForEmployeeAsync(target.IdEmployee, ct);
                else
                    Profile = null;
            }
            catch (Exception ex)
            {
                _suppressSelectionLoad = false;
                ShowStatus($"Không thể tải lý lịch trích ngang: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadResumeForEmployeeAsync(string employeeId, CancellationToken ct = default)
        {
            IsLoading = true;
            try
            {
                Profile = await _apiClient.GetEmployeeByIdAsync(employeeId, ct);
                Task<List<En_EmployeeAddress>> aTask = Safe(() => _apiClient.GetEmployeeAddressesAsync(employeeId, ct));
                Task<List<En_EmployeeContact>> cTask = Safe(() => _apiClient.GetEmployeeContactsAsync(employeeId, ct));
                Task<List<En_EmployeeFamily>> fTask = Safe(() => _apiClient.GetEmployeeFamilyAsync(employeeId, ct));
                Task<List<En_EmployeeBankAccount>> bTask = Safe(() => _apiClient.GetEmployeeBankAccountsAsync(employeeId, ct));
                Task<List<En_EmploymentContract>> conTask = Safe(() => _apiClient.GetContractsAsync(50, employeeId, ct));
                Task<List<En_EmployeeRequiredDocument>> docTask = Safe(() => _apiClient.GetEmployeeRequiredDocumentsAsync(employeeId, ct));
                Task<List<En_EmployeeProbationEvaluation>> probTask = Safe(() => _apiClient.GetEmployeeProbationEvaluationsAsync(employeeId, ct));
                await Task.WhenAll(aTask, cTask, fTask, bTask, conTask, docTask, probTask);

                Replace(Addresses, aTask.Result);
                Replace(Contacts, cTask.Result);
                Replace(FamilyMembers, fTask.Result);
                Replace(BankAccounts, bTask.Result);
                Replace(Contracts, conTask.Result);
                Replace(RequiredDocuments, docTask.Result);
                Replace(ProbationEvaluations, probTask.Result);
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải chi tiết lý lịch: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        // Thêm mới: Xuất bản Lý lịch trích ngang chuẩn in A4 (HTML UTF-8) để in trực tiếp trên mọi máy Windows kể cả khi chưa cài máy in mặc định.
        private void ExportPrintableResume()
        {
            if (Profile is null) return;
            try
            {
                // Sửa: Bỏ vị trí lưu cố định trong thư mục tạm; cho người dùng chọn nơi lưu, hủy thì không xuất.
                string safeId = string.Concat((Profile.IdEmployee ?? string.Empty).Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
                string fileName = $"LyLichTrichNgang_{safeId}_{DateTime.Now:yyyyMMdd_HHmm}.html";
                string? outPath = _fileDialog.ShowSaveFileDialog(fileName, "Tệp HTML (*.html)|*.html", ".html", "Lưu lý lịch trích ngang");
                if (string.IsNullOrWhiteSpace(outPath)) return;
                StringBuilder sb = new();
                sb.AppendLine("<!DOCTYPE html><html lang='vi'><head><meta charset='utf-8'><title>Lý lịch trích ngang</title>");
                sb.AppendLine("<style>body{font-family:Segoe UI,Arial,sans-serif;max-width:820px;margin:24px auto;color:#111}h1{text-align:center}table{width:100%;border-collapse:collapse;margin:10px 0}th,td{border:1px solid #ccc;padding:6px 8px;text-align:left}</style></head><body>");
                sb.AppendLine($"<p><strong>{E(CompanyHeader)}</strong></p>");
                sb.AppendLine("<h1>SƠ YẾU LÝ LỊCH TRÍCH NGANG</h1>");
                sb.AppendLine($"<h2>{E(Profile.DisplayName)} ({E(Profile.IdEmployee)})</h2>");
                sb.AppendLine($"<p>Phòng ban: {E(Profile.DepartmentName)} | Chức vụ: {E(Profile.PositionName)} | Trạng thái: {E(Profile.EmploymentStatus)}</p>");
                sb.AppendLine($"<p>Ngày sinh: {E(BirthdayDisplay)} | Giới tính: {E(GenderDisplay)} | CCCD: {E(Profile.CitizenId)} | MST: {E(Profile.TaxCode)} | BHXH: {E(Profile.SocialInsuranceNo)}</p>");
                sb.AppendLine("<h3>Quan hệ gia đình</h3><table><tr><th>Họ tên</th><th>Quan hệ</th><th>Điện thoại</th><th>Phụ thuộc</th></tr>");
                foreach (En_EmployeeFamily f in FamilyMembers)
                    sb.AppendLine($"<tr><td>{E(f.FullName)}</td><td>{E(f.Relationship)}</td><td>{E(f.Phone)}</td><td>{(f.IsDependent ? "Có" : "Không")}</td></tr>");
                sb.AppendLine("</table><h3>Hợp đồng lao động</h3><table><tr><th>Số HĐ</th><th>Loại</th><th>Từ ngày</th><th>Đến ngày</th><th>Lương cơ bản</th></tr>");
                foreach (En_EmploymentContract c in Contracts)
                    sb.AppendLine($"<tr><td>{E(c.ContractNumber)}</td><td>{E(c.ContractType)}</td><td>{c.StartDate:dd/MM/yyyy}</td><td>{c.EndDate?.ToString("dd/MM/yyyy") ?? "—"}</td><td>{c.BaseSalary:N0}</td></tr>");
                sb.AppendLine("</table></body></html>");
                File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));
                ShowStatus($"Đã tạo bản in Lý lịch trích ngang tại: {outPath}", isError: false);
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể xuất bản in: {ex.Message}", isError: true);
            }
        }

        private static string E(string? s) => WebUtility.HtmlEncode(s ?? "—");
        private static async Task<List<T>> Safe<T>(Func<Task<List<T>>> loader) { try { return await loader(); } catch { return new List<T>(); } }
        private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items) { target.Clear(); foreach (T item in items) target.Add(item); }
        private void ShowStatus(string message, bool isError)
        {
            StatusMessage = message;
            IsErrorStatus = isError;
            HasStatusMessage = true;
            // Thay đổi: Hiện thông báo Lý lịch trích ngang bằng Toast nổi.
            if (isError) _toast.Error(message, "Lý lịch trích ngang");
            else _toast.Success(message, "Lý lịch trích ngang");
        }
    }
}
