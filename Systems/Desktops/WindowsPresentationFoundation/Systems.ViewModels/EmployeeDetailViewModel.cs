// Sửa: Cập nhật địa chỉ sang mô hình 2 cấp từ 01/07/2025.
// Thêm mới: ViewModel màn hình 02.2 Hồ sơ nhân sự chi tiết 8 tab — hỗ trợ tạo mới, chỉnh sửa, địa chỉ 2 cấp VN, gia đình, ngân hàng, hợp đồng, giấy tờ quá hạn, thử việc và công tác.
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
    /// ViewModel điều phối 8 tab của màn hình 02.2 Hồ sơ nhân sự chi tiết.
    /// </summary>
    public sealed class EmployeeDetailViewModel : OnChanged, In_EmployeeDetailViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        // Thêm mới: Dịch vụ Toast thay thế InfoBar trên màn hình 02.2 Hồ sơ nhân sự.
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _isCreateMode;
        private int _selectedTabIndex;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private bool _canCreate = true;
        private bool _canUpdate = true;

        // Tab 1: Thông tin chung
        private string _employeeId = string.Empty;
        private string _displayName = string.Empty;
        // Sửa: Đổi BirthdayText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _birthday;
        private string _genderOption = "Nam";
        private string _citizenId = string.Empty;
        private string _taxCode = string.Empty;
        private string _socialInsuranceNo = string.Empty;
        private int _dependentCount;
        private string? _selectedDepartmentId;
        private string? _selectedPositionId;
        private string _employmentStatus = "Active";
        // Sửa: Đổi HireDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _hireDate = DateTime.Today;
        private string _companyId = string.Empty;

        // Sửa: Tab 2 chuyển sang địa chỉ 2 cấp VN.
        private string _personalPhone = string.Empty;
        private string _workPhone = string.Empty;
        private string _personalEmail = string.Empty;
        private string _workEmail = string.Empty;
        private string _emergencyContactName = string.Empty;
        private string _emergencyRelationship = string.Empty;
        private string _emergencyPhone = string.Empty;
        private string _newAddressType = "Current";
        private string _newStreetAddress = string.Empty;
        private bool _newAddressIsPrimary = true;
        // Sửa: Bỏ cấp Quận/Huyện; chỉ lưu Tỉnh/Thành phố và Phường/Xã mới đang chọn.
        private En_VnProvince2025? _selectedProvince2025;
        private En_VnWard2025? _selectedWard2025;
        // Thêm mới: Đánh dấu lượt tải mới nhất để phản hồi chậm của địa chỉ cũ không ghi đè lựa chọn hiện tại.
        private int _wardLoadVersion;
        // Sửa: Đã xóa bộ đếm tải Quận/Huyện vì không còn tải cấp Quận/Huyện.

        // Tab 3: Gia đình
        private string _newFamilyFullName = string.Empty;
        private string _newFamilyRelationship = "Vợ/Chồng";
        // Sửa: Đổi NewFamilyDobText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newFamilyDob;
        private string _newFamilyPhone = string.Empty;
        private string _newFamilyOccupation = string.Empty;
        private bool _newFamilyIsDependent;
        private bool _newFamilyIsEmergency;

        // Tab 4: Tài khoản ngân hàng
        private string _newBankName = "Vietcombank";
        private string _newBankCode = "VCB";
        private string _newBankBranch = string.Empty;
        private string _newAccountNumber = string.Empty;
        private string _newAccountHolder = string.Empty;
        private bool _newBankIsPrimary = true;

        // Tab 5: Hợp đồng
        private string _newContractNumber = string.Empty;
        private string _newContractType = "FixedTerm";
        // Sửa: Đổi NewContractStartText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newContractStartDate = DateTime.Today;
        // Sửa: Đổi NewContractEndText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newContractEndDate = DateTime.Today.AddYears(1);
        private string _newBaseSalaryText = "15000000";
        private string _newInsuranceSalaryText = "15000000";

        // Tab 6: Giấy tờ hẹn nộp
        private string _newDocType = "CCCD";
        private string _newDocName = string.Empty;
        // Sửa: Đổi NewDocDueDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newDocDueDate = DateTime.Today.AddDays(14);
        private bool _newDocIsMandatory = true;
        private string _newDocStatus = "Pending";

        // Tab 7: Đánh giá thử việc
        private string _newProbEvaluatorId = "EMP001";
        // Sửa: Đổi NewProbStartText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newProbStartDate = DateTime.Today.AddMonths(-2);
        // Sửa: Đổi NewProbEndText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newProbEndDate = DateTime.Today;
        private string _newProbSkillText = "8.5";
        private string _newProbAttitudeText = "9.0";
        private string _newProbCultureText = "8.5";
        private string _newProbResult = "Pass";
        private string _newProbComments = string.Empty;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool IsCreateMode
        {
            get => _isCreateMode;
            private set
            {
                if (SetProperty(ref _isCreateMode, value))
                {
                    OnPropertyChanged(nameof(IsEditMode));
                    OnPropertyChanged(nameof(IsReadOnlySubsidiary));
                    OnPropertyChanged(nameof(ReadOnlySubsidiaryNotice));
                    OnPropertyChanged(nameof(CanSave));
                    OnPropertyChanged(nameof(HeaderTitle));
                }
            }
        }
        public bool IsEditMode => !IsCreateMode;
        public int SelectedTabIndex { get => _selectedTabIndex; set => SetProperty(ref _selectedTabIndex, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        // Thêm mới: Xác định hồ sơ thuộc công ty con khi công ty mẹ mở xem -> bật chế độ chỉ xem, tắt toàn bộ nút lưu/thêm.
        public bool IsReadOnlySubsidiary => !IsCreateMode
            && !string.IsNullOrWhiteSpace(CompanyId)
            && !string.IsNullOrWhiteSpace(_session.ActiveCompanyId)
            && !string.Equals(CompanyId, _session.ActiveCompanyId, StringComparison.OrdinalIgnoreCase);

        /// <summary>Thông báo hiển thị trong hộp thoại 02.2 khi mở hồ sơ nhân sự thuộc công ty con.</summary>
        public string ReadOnlySubsidiaryNotice => IsReadOnlySubsidiary
            ? $"Hồ sơ thuộc công ty con ({CompanyId}) — Công ty mẹ chỉ được phép xem, không được chỉnh sửa hoặc thêm dữ liệu."
            : string.Empty;

        // Sửa: Khóa toàn bộ quyền lưu/thêm khi đang mở hồ sơ công ty con ở chế độ chỉ xem.
        public bool CanSave => !IsReadOnlySubsidiary && (IsCreateMode ? _canCreate : _canUpdate);
        public string HeaderTitle => IsCreateMode
            ? "Thêm hồ sơ nhân sự mới"
            : $"Hồ sơ nhân sự: {DisplayName} ({EmployeeId})";

        public string EmployeeId { get => _employeeId; set { SetProperty(ref _employeeId, value); OnPropertyChanged(nameof(HeaderTitle)); } }
        public string DisplayName { get => _displayName; set { SetProperty(ref _displayName, value); OnPropertyChanged(nameof(HeaderTitle)); } }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay BirthdayText bằng Birthday kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? Birthday { get => _birthday; set => SetProperty(ref _birthday, value); }
        public string GenderOption { get => _genderOption; set => SetProperty(ref _genderOption, value); }
        public string CitizenId { get => _citizenId; set => SetProperty(ref _citizenId, value); }
        public string TaxCode { get => _taxCode; set => SetProperty(ref _taxCode, value); }
        public string SocialInsuranceNo { get => _socialInsuranceNo; set => SetProperty(ref _socialInsuranceNo, value); }
        public int DependentCount { get => _dependentCount; set => SetProperty(ref _dependentCount, value); }
        public string? SelectedDepartmentId { get => _selectedDepartmentId; set => SetProperty(ref _selectedDepartmentId, value); }
        public string? SelectedPositionId { get => _selectedPositionId; set => SetProperty(ref _selectedPositionId, value); }
        public string EmploymentStatus { get => _employmentStatus; set => SetProperty(ref _employmentStatus, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay HireDateText bằng HireDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? HireDate { get => _hireDate; set => SetProperty(ref _hireDate, value); }
        public string CompanyId
        {
            get => _companyId;
            private set
            {
                if (SetProperty(ref _companyId, value))
                {
                    OnPropertyChanged(nameof(IsReadOnlySubsidiary));
                    OnPropertyChanged(nameof(ReadOnlySubsidiaryNotice));
                    OnPropertyChanged(nameof(CanSave));
                }
            }
        }

        public string PersonalPhone { get => _personalPhone; set => SetProperty(ref _personalPhone, value); }
        public string WorkPhone { get => _workPhone; set => SetProperty(ref _workPhone, value); }
        public string PersonalEmail { get => _personalEmail; set => SetProperty(ref _personalEmail, value); }
        public string WorkEmail { get => _workEmail; set => SetProperty(ref _workEmail, value); }
        public string EmergencyContactName { get => _emergencyContactName; set => SetProperty(ref _emergencyContactName, value); }
        public string EmergencyRelationship { get => _emergencyRelationship; set => SetProperty(ref _emergencyRelationship, value); }
        public string EmergencyPhone { get => _emergencyPhone; set => SetProperty(ref _emergencyPhone, value); }
        public string NewAddressType { get => _newAddressType; set => SetProperty(ref _newAddressType, value); }
        public string NewStreetAddress { get => _newStreetAddress; set => SetProperty(ref _newStreetAddress, value); }
        public bool NewAddressIsPrimary { get => _newAddressIsPrimary; set => SetProperty(ref _newAddressIsPrimary, value); }

        // Thêm mới: Đổi Tỉnh/Thành phố sẽ tải trực tiếp danh sách Phường/Xã/Đặc khu.
        /// <summary>Tỉnh/Thành phố mới đang chọn.</summary>
        public En_VnProvince2025? SelectedProvince2025
        {
            get => _selectedProvince2025;
            set
            {
                if (SetProperty(ref _selectedProvince2025, value))
                    _ = LoadWardsForProvince2025Async(value?.Id ?? 0);
            }
        }

        /// <summary>Phường/Xã/Đặc khu mới đang chọn.</summary>
        public En_VnWard2025? SelectedWard2025 { get => _selectedWard2025; set => SetProperty(ref _selectedWard2025, value); }

        // Sửa: Giữ các thuộc tính cũ làm bí danh tương thích; giao diện mới không còn sử dụng.
        /// <summary>Thuộc tính cũ giữ để tương thích.</summary>
        [System.Obsolete("Dùng SelectedProvince2025.")]
        public En_VnProvince? SelectedProvince { get; set; }

        /// <summary>Thuộc tính cũ giữ để tương thích.</summary>
        [System.Obsolete("Dùng SelectedProvince2025 và SelectedWard2025.")]
        public En_VnDistrict? SelectedDistrict { get; set; }

        /// <summary>Thuộc tính cũ giữ để tương thích.</summary>
        [System.Obsolete("Dùng SelectedWard2025.")]
        public En_VnWard? SelectedWard { get; set; }

        public string NewFamilyFullName { get => _newFamilyFullName; set => SetProperty(ref _newFamilyFullName, value); }
        public string NewFamilyRelationship { get => _newFamilyRelationship; set => SetProperty(ref _newFamilyRelationship, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewFamilyDobText bằng NewFamilyDob kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewFamilyDob { get => _newFamilyDob; set => SetProperty(ref _newFamilyDob, value); }
        public string NewFamilyPhone { get => _newFamilyPhone; set => SetProperty(ref _newFamilyPhone, value); }
        public string NewFamilyOccupation { get => _newFamilyOccupation; set => SetProperty(ref _newFamilyOccupation, value); }
        public bool NewFamilyIsDependent { get => _newFamilyIsDependent; set => SetProperty(ref _newFamilyIsDependent, value); }
        public bool NewFamilyIsEmergency { get => _newFamilyIsEmergency; set => SetProperty(ref _newFamilyIsEmergency, value); }

        public string NewBankName { get => _newBankName; set => SetProperty(ref _newBankName, value); }
        public string NewBankCode { get => _newBankCode; set => SetProperty(ref _newBankCode, value); }
        public string NewBankBranch { get => _newBankBranch; set => SetProperty(ref _newBankBranch, value); }
        public string NewAccountNumber { get => _newAccountNumber; set => SetProperty(ref _newAccountNumber, value); }
        public string NewAccountHolder { get => _newAccountHolder; set => SetProperty(ref _newAccountHolder, value); }
        public bool NewBankIsPrimary { get => _newBankIsPrimary; set => SetProperty(ref _newBankIsPrimary, value); }

        public string NewContractNumber { get => _newContractNumber; set => SetProperty(ref _newContractNumber, value); }
        public string NewContractType { get => _newContractType; set => SetProperty(ref _newContractType, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewContractStartText bằng NewContractStartDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewContractStartDate { get => _newContractStartDate; set => SetProperty(ref _newContractStartDate, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewContractEndText bằng NewContractEndDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewContractEndDate { get => _newContractEndDate; set => SetProperty(ref _newContractEndDate, value); }
        public string NewBaseSalaryText { get => _newBaseSalaryText; set => SetProperty(ref _newBaseSalaryText, value); }
        public string NewInsuranceSalaryText { get => _newInsuranceSalaryText; set => SetProperty(ref _newInsuranceSalaryText, value); }

        public string NewDocType { get => _newDocType; set => SetProperty(ref _newDocType, value); }
        public string NewDocName { get => _newDocName; set => SetProperty(ref _newDocName, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewDocDueDateText bằng NewDocDueDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewDocDueDate { get => _newDocDueDate; set => SetProperty(ref _newDocDueDate, value); }
        public bool NewDocIsMandatory { get => _newDocIsMandatory; set => SetProperty(ref _newDocIsMandatory, value); }
        public string NewDocStatus { get => _newDocStatus; set => SetProperty(ref _newDocStatus, value); }

        public string NewProbEvaluatorId { get => _newProbEvaluatorId; set => SetProperty(ref _newProbEvaluatorId, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewProbStartText bằng NewProbStartDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewProbStartDate { get => _newProbStartDate; set => SetProperty(ref _newProbStartDate, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewProbEndText bằng NewProbEndDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewProbEndDate { get => _newProbEndDate; set => SetProperty(ref _newProbEndDate, value); }
        public string NewProbSkillText { get => _newProbSkillText; set => SetProperty(ref _newProbSkillText, value); }
        public string NewProbAttitudeText { get => _newProbAttitudeText; set => SetProperty(ref _newProbAttitudeText, value); }
        public string NewProbCultureText { get => _newProbCultureText; set => SetProperty(ref _newProbCultureText, value); }
        public string NewProbResult { get => _newProbResult; set => SetProperty(ref _newProbResult, value); }
        public string NewProbComments { get => _newProbComments; set => SetProperty(ref _newProbComments, value); }

        public ObservableCollection<En_Department> Departments { get; } = new();
        public ObservableCollection<En_CompanyPosition> Positions { get; } = new();
        public ObservableCollection<string> GenderOptions { get; } = new() { "Nam", "Nữ" };
        public ObservableCollection<string> EmploymentStatusOptions { get; } = new() { "Active", "Probation", "Resigned" };
        public ObservableCollection<string> AddressTypeOptions { get; } = new() { "Current", "Permanent" };
        public ObservableCollection<string> ContractTypeOptions { get; } = new() { "Probation", "FixedTerm", "Indefinite" };
        public ObservableCollection<string> DocStatusOptions { get; } = new() { "Pending", "Submitted", "Overdue" };
        public ObservableCollection<string> ProbationResultOptions { get; } = new() { "Pass", "Extend", "Fail", "Pending" };

        public ObservableCollection<En_EmployeeContact> Contacts { get; } = new();
        public ObservableCollection<En_EmployeeAddress> Addresses { get; } = new();
        // Sửa: Chuyển danh sách chọn địa chỉ sang mô hình 2 cấp.
        /// <summary>Danh sách 34 Tỉnh/Thành phố mới.</summary>
        public ObservableCollection<En_VnProvince2025> Provinces2025 { get; } = new();
        /// <summary>Danh sách Phường/Xã/Đặc khu mới.</summary>
        public ObservableCollection<En_VnWard2025> Wards2025 { get; } = new();

        // Sửa: Giữ các danh sách cũ để không làm hỏng mã đang dùng API công khai trước đây.
        /// <summary>Danh sách cũ giữ để tương thích.</summary>
        [System.Obsolete("Dùng Provinces2025.")]
        public ObservableCollection<En_VnProvince> Provinces { get; } = new();

        /// <summary>Danh sách cũ giữ để tương thích.</summary>
        [System.Obsolete("Dùng Provinces2025 và Wards2025.")]
        public ObservableCollection<En_VnDistrict> Districts { get; } = new();

        /// <summary>Danh sách cũ giữ để tương thích.</summary>
        [System.Obsolete("Dùng Wards2025.")]
        public ObservableCollection<En_VnWard> Wards { get; } = new();

        public ObservableCollection<En_EmployeeFamily> FamilyMembers { get; } = new();
        public ObservableCollection<En_EmployeeBankAccount> BankAccounts { get; } = new();
        public ObservableCollection<En_EmploymentContract> Contracts { get; } = new();
        public ObservableCollection<En_EmployeeRequiredDocument> RequiredDocuments { get; } = new();
        public ObservableCollection<En_EmployeeProbationEvaluation> ProbationEvaluations { get; } = new();
        public ObservableCollection<En_WorkRegime> WorkRegimes { get; } = new();
        public ObservableCollection<En_EmployeeLeaveBalance> LeaveBalances { get; } = new();
        public ObservableCollection<En_AttendanceRequest> RecentRequests { get; } = new();

        public ICommand BackToListCommand { get; }
        public ICommand OpenResumeCommand { get; }
        public ICommand SaveEmployeeCommand { get; }
        public ICommand SaveContactCommand { get; }
        public ICommand AddAddressCommand { get; }
        public ICommand AddFamilyCommand { get; }
        public ICommand AddBankAccountCommand { get; }
        public ICommand AddContractCommand { get; }
        public ICommand AddRequiredDocumentCommand { get; }
        public ICommand AddProbationCommand { get; }

        public event Action? BackToListRequested;
        public event Action<string>? OpenResumeRequested;
        // Thêm mới: Sự kiện báo đã lưu thành công để danh sách 02.1 tự động tải lại.
        public event Action? EmployeeSaved;

        public EmployeeDetailViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _toast = toastService ?? ToastService.Default;
            BackToListCommand = new RelayCommand<object>(_ => BackToListRequested?.Invoke());
            OpenResumeCommand = new RelayCommand<object>(_ => { if (!IsCreateMode && !string.IsNullOrWhiteSpace(EmployeeId)) OpenResumeRequested?.Invoke(EmployeeId); });
            SaveEmployeeCommand = new RelayCommand<object>(_ => _ = SaveEmployeeAsync());
            SaveContactCommand = new RelayCommand<object>(_ => _ = SaveContactAsync());
            AddAddressCommand = new RelayCommand<object>(_ => _ = AddAddressAsync());
            AddFamilyCommand = new RelayCommand<object>(_ => _ = AddFamilyAsync());
            AddBankAccountCommand = new RelayCommand<object>(_ => _ = AddBankAccountAsync());
            AddContractCommand = new RelayCommand<object>(_ => _ = AddContractAsync());
            AddRequiredDocumentCommand = new RelayCommand<object>(_ => _ = AddRequiredDocumentAsync());
            AddProbationCommand = new RelayCommand<object>(_ => _ = AddProbationAsync());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            if (menuItem is null) return;
            _canCreate = menuItem.CanCreate;
            _canUpdate = menuItem.CanUpdate;
            OnPropertyChanged(nameof(CanSave));
        }

        public async Task LoadForCreateAsync(CancellationToken ct = default)
        {
            IsLoading = true;
            IsCreateMode = true;
            SelectedTabIndex = 0;
            HasStatusMessage = false;
            EmployeeId = "EMP" + DateTime.Now.ToString("HHmmss");
            DisplayName = string.Empty;
            // Sửa: Giữ ngày sinh mặc định của hồ sơ mới nhưng lưu dưới dạng DateTime.
            Birthday = new DateTime(1995, 1, 1);
            GenderOption = "Nam";
            CitizenId = string.Empty;
            TaxCode = string.Empty;
            SocialInsuranceNo = string.Empty;
            DependentCount = 0;
            EmploymentStatus = "Active";
            // Sửa: Đặt lại HireDate bằng DateTime thay cho chuỗi.
            HireDate = DateTime.Today;
            CompanyId = _session.ActiveCompanyId;
            ClearChildLists();
            try
            {
                await LoadReferenceLookupsAsync(ct);
                // Thêm mới: Chọn sẵn phòng ban và chức vụ đầu tiên khi mở biểu mẫu tạo mới nhân sự để thao tác nhanh hơn.
                SelectedDepartmentId = Departments.FirstOrDefault()?.Id;
                SelectedPositionId = Positions.FirstOrDefault()?.Id;
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải danh mục phòng ban/chức vụ: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task LoadEmployeeAsync(string employeeId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(employeeId)) return;
            IsLoading = true;
            IsCreateMode = false;
            HasStatusMessage = false;
            try
            {
                await LoadReferenceLookupsAsync(ct);
                En_EmployeeProfile profile = await _apiClient.GetEmployeeByIdAsync(employeeId, ct);
                EmployeeId = profile.IdEmployee;
                DisplayName = profile.DisplayName;
                // Sửa: Lấy trực tiếp ngày sinh từ API, giữ null nếu hồ sơ chưa có dữ liệu.
                Birthday = profile.Birthday?.Date;
                GenderOption = profile.Gender == false ? "Nữ" : "Nam";
                CitizenId = profile.CitizenId ?? string.Empty;
                TaxCode = profile.TaxCode ?? string.Empty;
                SocialInsuranceNo = profile.SocialInsuranceNo ?? string.Empty;
                DependentCount = profile.DependentCount;
                SelectedDepartmentId = profile.IdDepartment;
                SelectedPositionId = profile.IdPosition;
                EmploymentStatus = string.IsNullOrWhiteSpace(profile.EmploymentStatus) ? "Active" : profile.EmploymentStatus;
                // Sửa: Lấy trực tiếp ngày vào làm từ API, giữ null nếu hồ sơ chưa có dữ liệu.
                HireDate = profile.HireDate?.Date;
                CompanyId = string.IsNullOrWhiteSpace(profile.CompanyId) ? _session.ActiveCompanyId : profile.CompanyId;
                NewAccountHolder = profile.DisplayName.ToUpperInvariant();

                await LoadEmployeeSubRecordsAsync(employeeId, ct);
            }
            catch (Exception ex)
            {
                ShowStatus($"Không thể tải hồ sơ nhân sự '{employeeId}': {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadReferenceLookupsAsync(CancellationToken ct)
        {
            Task<List<En_Department>> dTask = _apiClient.GetDepartmentsAsync(ct);
            Task<List<En_CompanyPosition>> pTask = _apiClient.GetPositionsAsync(ct);
            Task<List<En_VnProvince2025>> provTask = _apiClient.GetProvinces2025Async(ct); // Sửa: Tải 34 Tỉnh/Thành phố mới.
            Task<List<En_WorkRegime>> regTask = _apiClient.GetWorkRegimesAsync(ct);
            await Task.WhenAll(dTask, pTask, provTask, regTask);

            Replace(Departments, dTask.Result);
            Replace(Positions, pTask.Result);
            // Sửa: Hiển thị danh sách Tỉnh/Thành phố mới.
            Replace(Provinces2025, provTask.Result);
            Replace(WorkRegimes, regTask.Result);
            // Sửa: Chọn Tỉnh/Thành phố mới đầu tiên khi mở màn hình.
            if (SelectedProvince2025 is null && Provinces2025.Count > 0)
                SelectedProvince2025 = Provinces2025[0];
        }

        private async Task LoadEmployeeSubRecordsAsync(string employeeId, CancellationToken ct)
        {
            Task<List<En_EmployeeContact>> cTask = Safe(() => _apiClient.GetEmployeeContactsAsync(employeeId, ct));
            Task<List<En_EmployeeAddress>> aTask = Safe(() => _apiClient.GetEmployeeAddressesAsync(employeeId, ct));
            Task<List<En_EmployeeFamily>> fTask = Safe(() => _apiClient.GetEmployeeFamilyAsync(employeeId, ct));
            Task<List<En_EmployeeBankAccount>> bTask = Safe(() => _apiClient.GetEmployeeBankAccountsAsync(employeeId, ct));
            Task<List<En_EmploymentContract>> conTask = Safe(() => _apiClient.GetContractsAsync(50, employeeId, ct));
            Task<List<En_EmployeeRequiredDocument>> docTask = Safe(() => _apiClient.GetEmployeeRequiredDocumentsAsync(employeeId, ct));
            Task<List<En_EmployeeProbationEvaluation>> probTask = Safe(() => _apiClient.GetEmployeeProbationEvaluationsAsync(employeeId, ct));
            Task<List<En_EmployeeLeaveBalance>> balTask = Safe(() => _apiClient.GetLeaveBalancesAsync(employeeId, DateTime.Today.Year, ct));
            Task<List<En_AttendanceRequest>> reqTask = Safe(() => _apiClient.GetAttendanceRequestsAsync(20, employeeId, null, null, ct));

            await Task.WhenAll(cTask, aTask, fTask, bTask, conTask, docTask, probTask, balTask, reqTask);

            Replace(Contacts, cTask.Result);
            if (Contacts.Count > 0)
            {
                En_EmployeeContact c = Contacts[0];
                PersonalPhone = c.PersonalPhone ?? string.Empty;
                WorkPhone = c.WorkPhone ?? string.Empty;
                PersonalEmail = c.PersonalEmail ?? string.Empty;
                WorkEmail = c.WorkEmail ?? string.Empty;
                EmergencyContactName = c.EmergencyContactName ?? string.Empty;
                EmergencyRelationship = c.EmergencyRelationship ?? string.Empty;
                EmergencyPhone = c.EmergencyPhone ?? string.Empty;
            }

            Replace(Addresses, aTask.Result);
            Replace(FamilyMembers, fTask.Result);
            Replace(BankAccounts, bTask.Result);
            Replace(Contracts, conTask.Result);
            // Đánh dấu trạng thái Overdue cho các giấy tờ quá hạn chưa nộp.
            foreach (En_EmployeeRequiredDocument doc in docTask.Result)
            {
                if (!string.Equals(doc.Status, "Submitted", StringComparison.OrdinalIgnoreCase) && doc.DueDate.Date < DateTime.Today)
                    doc.Status = "Overdue";
            }
            Replace(RequiredDocuments, docTask.Result);
            Replace(ProbationEvaluations, probTask.Result);
            Replace(LeaveBalances, balTask.Result);
            Replace(RecentRequests, reqTask.Result);
        }

        // Sửa: Đã bỏ bước tải Quận/Huyện vì từ 01/07/2025 Phường/Xã trực thuộc trực tiếp Tỉnh/Thành phố.
        // Xóa Phường/Xã đã chọn ngay khi đổi Tỉnh/Thành phố và bỏ qua kết quả tải đã cũ.
        private async Task LoadWardsForProvince2025Async(int provinceId)
        {
            int version = ++_wardLoadVersion;
            SelectedWard2025 = null;
            Wards2025.Clear();
            if (provinceId <= 0) return;
            try
            {
                List<En_VnWard2025> list = await _apiClient.GetWardsByProvince2025Async(provinceId);
                if (version != _wardLoadVersion) return;
                Replace(Wards2025, list);
                if (Wards2025.Count > 0)
                {
                    SelectedWard2025 = Wards2025[0];
                }
                else
                {
                    _toast.Warning($"Tỉnh/Thành phố {SelectedProvince2025?.Name} chưa có dữ liệu Phường/Xã.", "Địa chỉ");
                }
            }
            catch (Exception ex)
            {
                if (version == _wardLoadVersion)
                    _toast.Error($"Không thể tải danh sách Phường/Xã: {ex.Message}", "Địa chỉ");
            }
        }

        private async Task SaveEmployeeAsync()
        {
            if (!CanSave) return;
            if (string.IsNullOrWhiteSpace(DisplayName))
            {
                ShowStatus("Vui lòng nhập họ và tên nhân sự.", isError: true);
                return;
            }

            // Thêm mới: Ngày sinh phải hợp lệ và không được sau ngày vào làm hoặc hôm nay.
            if (Birthday.HasValue && (Birthday.Value.Date > DateTime.Today || (HireDate.HasValue && Birthday.Value.Date > HireDate.Value.Date)))
            {
                ShowStatus("Ngày sinh không được sau hôm nay hoặc sau ngày vào làm.", isError: true);
                return;
            }

            IsLoading = true;
            try
            {
                // Sửa: Dùng trực tiếp DateTime? từ DatePicker và bỏ phần giờ trước khi gửi API.
                DateTime? birthday = Birthday?.Date;
                DateTime? hireDate = HireDate?.Date;
                bool gender = !string.Equals(GenderOption, "Nữ", StringComparison.OrdinalIgnoreCase);

                if (IsCreateMode)
                {
                    string trimmedId = EmployeeId.Trim();
                    if (string.IsNullOrWhiteSpace(trimmedId))
                    {
                        ShowStatus("Vui lòng nhập mã nhân sự.", isError: true);
                        return;
                    }
                    // Thêm mới: Kiểm tra độ dài mã nhân sự khớp giới hạn VARCHAR(12) trong SQL Server và bắt buộc chọn phòng ban/chức vụ nếu có danh mục.
                    if (trimmedId.Length > 12)
                    {
                        ShowStatus("Mã nhân sự tối đa 12 ký tự (theo chuẩn SQL VARCHAR(12)).", isError: true);
                        return;
                    }
                    if (Departments.Count > 0 && string.IsNullOrWhiteSpace(SelectedDepartmentId))
                    {
                        ShowStatus("Vui lòng chọn phòng ban cho nhân sự mới.", isError: true);
                        return;
                    }
                    if (Positions.Count > 0 && string.IsNullOrWhiteSpace(SelectedPositionId))
                    {
                        ShowStatus("Vui lòng chọn chức vụ cho nhân sự mới.", isError: true);
                        return;
                    }

                    En_CreateEmployeeRequest req = new()
                    {
                        Id = trimmedId,
                        DisplayName = DisplayName.Trim(),
                        Birthday = birthday,
                        Gender = gender,
                        CitizenId = NullIfEmpty(CitizenId),
                        TaxCode = NullIfEmpty(TaxCode),
                        SocialInsuranceNo = NullIfEmpty(SocialInsuranceNo),
                        DependentCount = DependentCount,
                        IdDepartment = SelectedDepartmentId,
                        IdPosition = SelectedPositionId,
                        EmploymentStatus = EmploymentStatus,
                        HireDate = hireDate ?? DateTime.Today,
                        CompanyId = string.IsNullOrWhiteSpace(CompanyId) ? _session.ActiveCompanyId : CompanyId
                    };
                    await _apiClient.CreateEmployeeAsync(req);
                    IsCreateMode = false;
                    IsLoading = false;
                    // Thay đổi: Tải lại hồ sơ nhân sự vừa tạo từ API và hiện Toast thành công.
                    await LoadEmployeeAsync(req.Id);
                    ShowStatus($"Đã tạo mới hồ sơ nhân sự '{req.Id} - {req.DisplayName}' thành công.", isError: false);
                }
                else
                {
                    En_UpdateEmployeeRequest req = new()
                    {
                        DisplayName = DisplayName.Trim(),
                        Birthday = birthday,
                        Gender = gender,
                        CitizenId = NullIfEmpty(CitizenId),
                        TaxCode = NullIfEmpty(TaxCode),
                        SocialInsuranceNo = NullIfEmpty(SocialInsuranceNo),
                        DependentCount = DependentCount,
                        IdDepartment = SelectedDepartmentId,
                        IdPosition = SelectedPositionId,
                        EmploymentStatus = EmploymentStatus,
                        CompanyId = CompanyId
                    };
                    await _apiClient.UpdateEmployeeAsync(EmployeeId, req);
                    ShowStatus($"Đã lưu thay đổi hồ sơ nhân sự '{EmployeeId}' thành công.", isError: false);
                }
            }
            catch (Exception ex)
            {
                ShowStatus($"Lưu hồ sơ nhân sự thất bại: {ex.Message}", isError: true);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SaveContactAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm liên hệ.", isError: true); return; }
            try
            {
                En_EmployeeContact req = new()
                {
                    IdEmployee = EmployeeId,
                    PersonalPhone = NullIfEmpty(PersonalPhone),
                    WorkPhone = NullIfEmpty(WorkPhone),
                    PersonalEmail = NullIfEmpty(PersonalEmail),
                    WorkEmail = NullIfEmpty(WorkEmail),
                    EmergencyContactName = NullIfEmpty(EmergencyContactName),
                    EmergencyRelationship = NullIfEmpty(EmergencyRelationship),
                    EmergencyPhone = NullIfEmpty(EmergencyPhone),
                    IsPrimary = true
                };
                await _apiClient.AddEmployeeContactAsync(EmployeeId, req);
                Replace(Contacts, await _apiClient.GetEmployeeContactsAsync(EmployeeId));
                ShowStatus("Đã lưu thông tin liên hệ thành công.", isError: false);
            }
            catch (Exception ex) { ShowStatus($"Lỗi lưu liên hệ: {ex.Message}", isError: true); }
        }

        private async Task AddAddressAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm địa chỉ.", isError: true); return; }
            // Sửa: Chỉ yêu cầu Tỉnh/Thành phố và Phường/Xã; chặn Phường/Xã không thuộc tỉnh đang chọn.
            if (SelectedProvince2025 is null || SelectedWard2025 is null
                || SelectedWard2025.ProvinceId != SelectedProvince2025.Id
                || string.IsNullOrWhiteSpace(NewStreetAddress))
            {
                ShowStatus("Vui lòng chọn đầy đủ Tỉnh/Thành phố, Phường/Xã và nhập số nhà, đường.", isError: true);
                return;
            }
            try
            {
                En_CreateEmployeeAddressRequest req = new()
                {
                    AddressType = NewAddressType,
                    // Sửa: Gửi mã Phường/Xã mới thay cho mã Phường/Xã cũ.
                    Ward2025Id = SelectedWard2025.Id,
                    StreetAddress = NewStreetAddress.Trim(),
                    IsPrimary = NewAddressIsPrimary
                };
                await _apiClient.AddEmployeeAddressAsync(EmployeeId, req);
                NewStreetAddress = string.Empty;
                Replace(Addresses, await _apiClient.GetEmployeeAddressesAsync(EmployeeId));
                ShowStatus("Đã thêm địa chỉ hành chính 2 cấp thành công.", isError: false); // Sửa: Thông báo theo mô hình địa chỉ mới.
            }
            catch (Exception ex) { ShowStatus($"Lỗi thêm địa chỉ: {ex.Message}", isError: true); }
        }

        private async Task AddFamilyAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm quan hệ gia đình.", isError: true); return; }
            if (string.IsNullOrWhiteSpace(NewFamilyFullName)) { ShowStatus("Vui lòng nhập họ tên người thân.", isError: true); return; }
            // Thêm mới: Chặn ngày sinh người thân ở tương lai.
            if (NewFamilyDob.HasValue && NewFamilyDob.Value.Date > DateTime.Today) { ShowStatus("Ngày sinh người thân không được sau hôm nay.", isError: true); return; }
            try
            {
                En_EmployeeFamily req = new()
                {
                    IdEmployee = EmployeeId,
                    FullName = NewFamilyFullName.Trim(),
                    Relationship = NewFamilyRelationship.Trim(),
                    // Sửa: Lấy ngày sinh người thân trực tiếp từ DatePicker.
                    DateOfBirth = NewFamilyDob?.Date,
                    Phone = NullIfEmpty(NewFamilyPhone),
                    Occupation = NullIfEmpty(NewFamilyOccupation),
                    IsDependent = NewFamilyIsDependent,
                    IsEmergencyContact = NewFamilyIsEmergency
                };
                await _apiClient.AddEmployeeFamilyAsync(req);
                NewFamilyFullName = string.Empty;
                NewFamilyPhone = string.Empty;
                // Sửa: Xóa luôn ngày sinh đã chọn sau khi thêm người thân, chuẩn bị cho lần nhập tiếp theo.
                NewFamilyOccupation = string.Empty;
                NewFamilyDob = null;
                Replace(FamilyMembers, await _apiClient.GetEmployeeFamilyAsync(EmployeeId));
                ShowStatus("Đã thêm thành viên gia đình thành công.", isError: false);
            }
            catch (Exception ex) { ShowStatus($"Lỗi thêm quan hệ gia đình: {ex.Message}", isError: true); }
        }

        private async Task AddBankAccountAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm tài khoản ngân hàng.", isError: true); return; }
            if (string.IsNullOrWhiteSpace(NewAccountNumber)) { ShowStatus("Vui lòng nhập số tài khoản.", isError: true); return; }
            try
            {
                En_EmployeeBankAccount req = new()
                {
                    IdEmployee = EmployeeId,
                    BankName = NewBankName.Trim(),
                    BankCode = NullIfEmpty(NewBankCode),
                    BranchName = NullIfEmpty(NewBankBranch),
                    AccountNumber = NewAccountNumber.Trim(),
                    AccountHolderName = string.IsNullOrWhiteSpace(NewAccountHolder) ? DisplayName.ToUpperInvariant() : NewAccountHolder.Trim(),
                    IsPrimary = NewBankIsPrimary
                };
                await _apiClient.AddEmployeeBankAccountAsync(req);
                NewAccountNumber = string.Empty;
                Replace(BankAccounts, await _apiClient.GetEmployeeBankAccountsAsync(EmployeeId));
                ShowStatus("Đã thêm tài khoản ngân hàng thành công.", isError: false);
            }
            catch (Exception ex) { ShowStatus($"Lỗi thêm tài khoản ngân hàng: {ex.Message}", isError: true); }
        }

        private async Task AddContractAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm hợp đồng.", isError: true); return; }
            if (string.IsNullOrWhiteSpace(NewContractNumber)) { ShowStatus("Vui lòng nhập số hợp đồng.", isError: true); return; }
            // Thêm mới: Kiểm tra ngày bắt đầu bắt buộc và thứ tự ngày hợp đồng.
            if (!NewContractStartDate.HasValue) { ShowStatus("Vui lòng chọn ngày bắt đầu hợp đồng.", isError: true); return; }
            if (NewContractEndDate.HasValue && NewContractStartDate.Value.Date > NewContractEndDate.Value.Date) { ShowStatus("Ngày bắt đầu hợp đồng phải trước hoặc bằng ngày kết thúc.", isError: true); return; }
            try
            {
                En_EmploymentContract req = new()
                {
                    IdEmployee = EmployeeId,
                    ContractNumber = NewContractNumber.Trim(),
                    ContractType = NewContractType,
                    // Sửa: Lấy ngày hợp đồng trực tiếp từ DatePicker; ngày kết thúc có thể để trống.
                    StartDate = NewContractStartDate.Value.Date,
                    EndDate = NewContractEndDate?.Date,
                    BaseSalary = ParseDecimal(NewBaseSalaryText),
                    InsuranceSalary = ParseDecimal(NewInsuranceSalaryText),
                    ContractStatus = "Active"
                };
                await _apiClient.CreateContractAsync(req);
                NewContractNumber = string.Empty;
                Replace(Contracts, await _apiClient.GetContractsAsync(50, EmployeeId));
                ShowStatus("Đã thêm hợp đồng lao động thành công.", isError: false);
            }
            catch (Exception ex) { ShowStatus($"Lỗi thêm hợp đồng: {ex.Message}", isError: true); }
        }

        private async Task AddRequiredDocumentAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm giấy tờ.", isError: true); return; }
            if (string.IsNullOrWhiteSpace(NewDocName)) { ShowStatus("Vui lòng nhập tên giấy tờ.", isError: true); return; }
            // Thêm mới: Không tự thay ngày khác khi người dùng xóa hạn nộp.
            if (!NewDocDueDate.HasValue) { ShowStatus("Vui lòng chọn hạn nộp giấy tờ.", isError: true); return; }
            try
            {
                En_EmployeeRequiredDocument req = new()
                {
                    IdEmployee = EmployeeId,
                    DocumentType = NewDocType.Trim(),
                    DocumentName = NewDocName.Trim(),
                    // Sửa: Lấy hạn nộp trực tiếp từ DatePicker.
                    DueDate = NewDocDueDate.Value.Date,
                    IsMandatory = NewDocIsMandatory,
                    Status = NewDocStatus
                };
                await _apiClient.AddEmployeeRequiredDocumentAsync(req);
                NewDocName = string.Empty;
                List<En_EmployeeRequiredDocument> list = await _apiClient.GetEmployeeRequiredDocumentsAsync(EmployeeId);
                foreach (En_EmployeeRequiredDocument doc in list)
                    if (!string.Equals(doc.Status, "Submitted", StringComparison.OrdinalIgnoreCase) && doc.DueDate.Date < DateTime.Today)
                        doc.Status = "Overdue";
                Replace(RequiredDocuments, list);
                ShowStatus("Đã thêm giấy tờ hồ sơ thành công.", isError: false);
            }
            catch (Exception ex) { ShowStatus($"Lỗi thêm giấy tờ: {ex.Message}", isError: true); }
        }

        private async Task AddProbationAsync()
        {
            if (IsCreateMode) { ShowStatus("Vui lòng lưu Thông tin chung trước khi thêm đánh giá thử việc.", isError: true); return; }
            // Thêm mới: Kiểm tra khoảng thời gian thử việc trước khi lưu.
            if (!NewProbStartDate.HasValue || !NewProbEndDate.HasValue) { ShowStatus("Vui lòng chọn ngày bắt đầu và kết thúc thử việc.", isError: true); return; }
            if (NewProbStartDate.Value.Date > NewProbEndDate.Value.Date) { ShowStatus("Ngày bắt đầu thử việc phải trước hoặc bằng ngày kết thúc.", isError: true); return; }
            try
            {
                decimal skill = ParseDecimal(NewProbSkillText);
                decimal attitude = ParseDecimal(NewProbAttitudeText);
                decimal culture = ParseDecimal(NewProbCultureText);
                En_EmployeeProbationEvaluation req = new()
                {
                    IdEmployee = EmployeeId,
                    EvaluatorId = string.IsNullOrWhiteSpace(NewProbEvaluatorId) ? "EMP001" : NewProbEvaluatorId.Trim(),
                    // Sửa: Lấy khoảng thời gian thử việc trực tiếp từ DatePicker.
                    ProbationStartDate = NewProbStartDate.Value.Date,
                    ProbationEndDate = NewProbEndDate.Value.Date,
                    EvaluationDate = DateTime.Today,
                    SkillScore = skill,
                    AttitudeScore = attitude,
                    CultureFitScore = culture,
                    OverallScore = Math.Round((skill + attitude + culture) / 3m, 2),
                    Result = NewProbResult,
                    Comments = NullIfEmpty(NewProbComments)
                };
                await _apiClient.AddEmployeeProbationEvaluationAsync(req);
                NewProbComments = string.Empty;
                Replace(ProbationEvaluations, await _apiClient.GetEmployeeProbationEvaluationsAsync(EmployeeId));
                ShowStatus("Đã lưu phiếu đánh giá thử việc thành công.", isError: false);
            }
            catch (Exception ex) { ShowStatus($"Lỗi thêm đánh giá thử việc: {ex.Message}", isError: true); }
        }

        private void ClearChildLists()
        {
            Contacts.Clear(); Addresses.Clear(); FamilyMembers.Clear(); BankAccounts.Clear();
            Contracts.Clear(); RequiredDocuments.Clear(); ProbationEvaluations.Clear();
            LeaveBalances.Clear(); RecentRequests.Clear();
        }

        private static async Task<List<T>> Safe<T>(Func<Task<List<T>>> loader)
        {
            try { return await loader(); } catch { return new List<T>(); }
        }

        private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
        {
            target.Clear();
            foreach (T item in items) target.Add(item);
        }

        // Đã xóa TryParseDate: các trường ngày nay là DateTime? nên không còn phân tích chuỗi.

        private static decimal ParseDecimal(string? text)
            => decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal d) ? d : 0m;

        private static string? NullIfEmpty(string? text)
            => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        private void ShowStatus(string message, bool isError)
        {
            StatusMessage = message;
            IsErrorStatus = isError;
            HasStatusMessage = true;
            // Thay đổi: Hiển thị thông báo kết quả lưu/thêm dữ liệu hồ sơ nhân sự bằng Toast nổi.
            if (isError) _toast.Error(message, "Hồ sơ nhân sự");
            else _toast.Success(message, "Hồ sơ nhân sự");
        }
    }
}
