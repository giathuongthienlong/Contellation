// Thêm mới: ViewModel màn hình 05.3 Hợp đồng · Tài sản · Đào tạo kết nối đầy đủ API Contracts, Assets và Training.
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interfaces.Control;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>ViewModel điều phối màn hình 05.3 Hợp đồng · Tài sản · Đào tạo.</summary>
    public sealed class ContractsAssetsTrainingViewModel : OnChanged, In_ContractsAssetsTrainingViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _canCreate = true;

        private En_EmployeeProfile? _newContractEmployee;
        private string _newContractNumber = string.Empty;
        private string _newContractType = "FixedTerm1Y";
        private string _newContractStartText = DateTime.Today.ToString("yyyy-MM-dd");
        private string _newContractEndText = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd");
        private string _newContractSalaryText = "15000000";

        private string _newAssetCode = string.Empty;
        private string _newAssetName = string.Empty;
        private string _newAssetCategory = "Laptop";
        private string _newAssetSerial = string.Empty;
        private En_CompanyAsset? _assignAssetItem;
        private En_EmployeeProfile? _assignEmployee;
        private string _assignCondition = "Mới 100%";

        private string _newCourseCode = string.Empty;
        private string _newCourseName = string.Empty;
        private string _newCourseTrainer = string.Empty;
        private string _newCourseStartText = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd");
        private En_TrainingCourse? _enrollCourse;
        private En_EmployeeProfile? _enrollEmployee;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public int TotalContracts => Contracts.Count;
        public int ExpiringContracts => Contracts.Count(c => c.EndDate.HasValue && c.EndDate.Value.Date <= DateTime.Today.AddDays(30) && c.EndDate.Value.Date >= DateTime.Today);
        public int TotalAssets => Assets.Count;
        public int TotalCourses => Courses.Count;

        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<En_EmploymentContract> Contracts { get; } = new();
        public ObservableCollection<En_CompanyAsset> Assets { get; } = new();
        public ObservableCollection<En_EmployeeAssetAssignment> AssetAssignments { get; } = new();
        public ObservableCollection<En_TrainingCourse> Courses { get; } = new();
        public ObservableCollection<En_TrainingEnrollment> Enrollments { get; } = new();
        public ObservableCollection<string> ContractTypeOptions { get; } = new() { "Probation", "FixedTerm1Y", "FixedTerm3Y", "Indefinite" };

        public En_EmployeeProfile? NewContractEmployee { get => _newContractEmployee; set => SetProperty(ref _newContractEmployee, value); }
        public string NewContractNumber { get => _newContractNumber; set => SetProperty(ref _newContractNumber, value); }
        public string NewContractType { get => _newContractType; set => SetProperty(ref _newContractType, value); }
        public string NewContractStartText { get => _newContractStartText; set => SetProperty(ref _newContractStartText, value); }
        public string NewContractEndText { get => _newContractEndText; set => SetProperty(ref _newContractEndText, value); }
        public string NewContractSalaryText { get => _newContractSalaryText; set => SetProperty(ref _newContractSalaryText, value); }

        public string NewAssetCode { get => _newAssetCode; set => SetProperty(ref _newAssetCode, value); }
        public string NewAssetName { get => _newAssetName; set => SetProperty(ref _newAssetName, value); }
        public string NewAssetCategory { get => _newAssetCategory; set => SetProperty(ref _newAssetCategory, value); }
        public string NewAssetSerial { get => _newAssetSerial; set => SetProperty(ref _newAssetSerial, value); }
        public En_CompanyAsset? AssignAssetItem { get => _assignAssetItem; set => SetProperty(ref _assignAssetItem, value); }
        public En_EmployeeProfile? AssignEmployee { get => _assignEmployee; set => SetProperty(ref _assignEmployee, value); }
        public string AssignCondition { get => _assignCondition; set => SetProperty(ref _assignCondition, value); }

        public string NewCourseCode { get => _newCourseCode; set => SetProperty(ref _newCourseCode, value); }
        public string NewCourseName { get => _newCourseName; set => SetProperty(ref _newCourseName, value); }
        public string NewCourseTrainer { get => _newCourseTrainer; set => SetProperty(ref _newCourseTrainer, value); }
        public string NewCourseStartText { get => _newCourseStartText; set => SetProperty(ref _newCourseStartText, value); }
        public En_TrainingCourse? EnrollCourse { get => _enrollCourse; set => SetProperty(ref _enrollCourse, value); }
        public En_EmployeeProfile? EnrollEmployee { get => _enrollEmployee; set => SetProperty(ref _enrollEmployee, value); }

        public ICommand RefreshCommand { get; }
        public ICommand OpenCreateContractDialogCommand { get; }
        public ICommand CreateContractCommand { get; }
        public ICommand OpenCreateAssetDialogCommand { get; }
        public ICommand CreateAssetCommand { get; }
        public ICommand OpenAssignAssetDialogCommand { get; }
        public ICommand AssignAssetCommand { get; }
        public ICommand OpenCreateCourseDialogCommand { get; }
        public ICommand CreateCourseCommand { get; }
        public ICommand OpenEnrollDialogCommand { get; }
        public ICommand EnrollCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public ContractsAssetsTrainingViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmDialogService dialog, In_ToastService toast)
        {
            _apiClient = apiClient;
            _session = session;
            _dialog = dialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(async _ => await LoadAsync());
            OpenCreateContractDialogCommand = new RelayCommand<object>(_ => { NewContractEmployee = OwnEmployees().FirstOrDefault(); NewContractNumber = $"HD-{DateTime.Now:yyyyMMddHHmm}"; _dialog.ShowDialog(this, "ContractCreateDialogTemplate", 600, 520); });
            CreateContractCommand = new RelayCommand<object>(async _ => await CreateContractAsync());
            OpenCreateAssetDialogCommand = new RelayCommand<object>(_ => { NewAssetCode = $"AST-{DateTime.Now:MMddHHmm}"; NewAssetName = string.Empty; NewAssetSerial = string.Empty; _dialog.ShowDialog(this, "AssetCreateDialogTemplate", 560, 480); });
            CreateAssetCommand = new RelayCommand<object>(async _ => await CreateAssetAsync());
            OpenAssignAssetDialogCommand = new RelayCommand<object>(_ => { AssignAssetItem = Assets.FirstOrDefault(a => string.Equals(a.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Assets.FirstOrDefault(); AssignEmployee = OwnEmployees().FirstOrDefault(); _dialog.ShowDialog(this, "AssetAssignDialogTemplate", 560, 440); });
            AssignAssetCommand = new RelayCommand<object>(async _ => await AssignAssetAsync());
            OpenCreateCourseDialogCommand = new RelayCommand<object>(_ => { NewCourseCode = $"CRS-{DateTime.Now:MMddHHmm}"; NewCourseName = string.Empty; NewCourseTrainer = string.Empty; _dialog.ShowDialog(this, "CourseCreateDialogTemplate", 560, 460); });
            CreateCourseCommand = new RelayCommand<object>(async _ => await CreateCourseAsync());
            OpenEnrollDialogCommand = new RelayCommand<object>(_ => { EnrollCourse = Courses.FirstOrDefault(c => string.Equals(c.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Courses.FirstOrDefault(); EnrollEmployee = OwnEmployees().FirstOrDefault(); _dialog.ShowDialog(this, "CourseEnrollDialogTemplate", 560, 400); });
            EnrollCommand = new RelayCommand<object>(async _ => await EnrollAsync());
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem) => CanCreate = menuItem?.CanCreate ?? true;

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            OnPropertyChanged(nameof(ActiveCompanyId));
            try
            {
                var empT = _apiClient.GetEmployeesAsync(ct);
                var conT = _apiClient.GetContractsAsync(100, ct);
                var astT = _apiClient.GetAssetsAsync(100, ct);
                var asgT = _apiClient.GetAssetAssignmentsAsync(null, 100, ct);
                var crsT = _apiClient.GetTrainingCoursesAsync(100, ct);
                var enrT = _apiClient.GetTrainingEnrollmentsAsync(null, null, 100, ct);
                await Task.WhenAll(empT, conT, astT, asgT, crsT, enrT);

                Employees.Clear(); foreach (var e in empT.Result) Employees.Add(e);
                Contracts.Clear(); foreach (var c in conT.Result) Contracts.Add(c);
                Assets.Clear(); foreach (var a in astT.Result) Assets.Add(a);
                AssetAssignments.Clear(); foreach (var g in asgT.Result) AssetAssignments.Add(g);
                Courses.Clear(); foreach (var c in crsT.Result) Courses.Add(c);
                Enrollments.Clear(); foreach (var e in enrT.Result) Enrollments.Add(e);
                OnPropertyChanged(nameof(TotalContracts));
                OnPropertyChanged(nameof(ExpiringContracts));
                OnPropertyChanged(nameof(TotalAssets));
                OnPropertyChanged(nameof(TotalCourses));
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.3 Hợp đồng · Tài sản · Đào tạo"); }
            finally { IsLoading = false; }
        }

        private IEnumerable<En_EmployeeProfile> OwnEmployees()
            => Employees.Where(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)).DefaultIfEmpty(Employees.FirstOrDefault()!).Where(e => e is not null);

        private async Task CreateContractAsync()
        {
            if (NewContractEmployee is null || string.IsNullOrWhiteSpace(NewContractNumber)) { _toast.Warning("Vui lòng chọn nhân sự và số hợp đồng.", "05.3 Hợp đồng"); return; }
            DateTime start = DateTime.TryParse(NewContractStartText, out DateTime s) ? s : DateTime.Today;
            DateTime? end = DateTime.TryParse(NewContractEndText, out DateTime e) ? e : null;
            decimal sal = decimal.TryParse(NewContractSalaryText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v) ? v : 15000000m;
            try
            {
                await _apiClient.CreateContractAsync(new En_EmploymentContract
                {
                    IdEmployee = NewContractEmployee.IdEmployee,
                    ContractNumber = NewContractNumber.Trim(),
                    ContractType = NewContractType,
                    StartDate = start,
                    EndDate = end,
                    BaseSalary = sal,
                    InsuranceSalary = sal,
                    ContractStatus = "Active",
                    RenewalAlertDays = 30
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo hợp đồng lao động.", "05.3 Hợp đồng");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.3 Hợp đồng"); }
        }

        private async Task CreateAssetAsync()
        {
            if (string.IsNullOrWhiteSpace(NewAssetCode) || string.IsNullOrWhiteSpace(NewAssetName)) { _toast.Warning("Nhập mã và tên tài sản.", "05.3 Tài sản"); return; }
            try
            {
                string id = NewAssetCode.Trim().ToUpperInvariant();
                await _apiClient.CreateAssetAsync(new En_CompanyAsset
                {
                    Id = id,
                    AssetCode = id,
                    DisplayName = NewAssetName.Trim(),
                    Category = NewAssetCategory?.Trim(),
                    SerialNumber = NewAssetSerial?.Trim(),
                    PurchaseDate = DateTime.Today,
                    AssetStatus = "Available"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã thêm tài sản công ty.", "05.3 Tài sản");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.3 Tài sản"); }
        }

        private async Task AssignAssetAsync()
        {
            if (AssignAssetItem is null || AssignEmployee is null) { _toast.Warning("Chọn tài sản và nhân sự nhận cấp phát.", "05.3 Tài sản"); return; }
            try
            {
                await _apiClient.AssignAssetAsync(new En_EmployeeAssetAssignment
                {
                    IdAsset = AssignAssetItem.Id,
                    IdEmployee = AssignEmployee.IdEmployee,
                    AssignedDate = DateTime.Today,
                    ConditionOnAssign = AssignCondition?.Trim(),
                    Status = "Assigned"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã cấp phát tài sản thành công.", "05.3 Tài sản");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.3 Tài sản"); }
        }

        private async Task CreateCourseAsync()
        {
            if (string.IsNullOrWhiteSpace(NewCourseCode) || string.IsNullOrWhiteSpace(NewCourseName)) { _toast.Warning("Nhập mã và tên khóa đào tạo.", "05.3 Đào tạo"); return; }
            DateTime start = DateTime.TryParse(NewCourseStartText, out DateTime s) ? s : DateTime.Today.AddDays(7);
            try
            {
                string id = NewCourseCode.Trim().ToUpperInvariant();
                await _apiClient.CreateTrainingCourseAsync(new En_TrainingCourse
                {
                    Id = id,
                    CourseCode = id,
                    DisplayName = NewCourseName.Trim(),
                    Trainer = NewCourseTrainer?.Trim(),
                    StartDate = start,
                    EndDate = start.AddDays(3),
                    Status = "Planned"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo khóa đào tạo.", "05.3 Đào tạo");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.3 Đào tạo"); }
        }

        private async Task EnrollAsync()
        {
            if (EnrollCourse is null || EnrollEmployee is null) { _toast.Warning("Chọn khóa học và nhân sự ghi danh.", "05.3 Đào tạo"); return; }
            try
            {
                await _apiClient.EnrollTrainingAsync(new En_TrainingEnrollment
                {
                    IdCourse = EnrollCourse.Id,
                    IdEmployee = EnrollEmployee.IdEmployee,
                    EnrollmentStatus = "Enrolled"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã ghi danh đào tạo.", "05.3 Đào tạo");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.3 Đào tạo"); }
        }
    }
}
