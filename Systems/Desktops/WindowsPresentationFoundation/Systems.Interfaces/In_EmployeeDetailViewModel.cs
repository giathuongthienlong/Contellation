// Thêm mới: Giao diện ViewModel màn hình 02.2 Hồ sơ nhân sự chi tiết 8 tab (tạo mới, chỉnh sửa, lưu qua API).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 02.2 Hồ sơ nhân sự chi tiết 8 tab.
    /// </summary>
    public interface In_EmployeeDetailViewModel
    {
        bool IsLoading { get; }
        bool IsCreateMode { get; }
        bool IsEditMode { get; }
        int SelectedTabIndex { get; set; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        bool CanSave { get; }
        // Thêm mới: Đánh dấu hồ sơ thuộc công ty con khi công ty mẹ mở xem (chỉ xem, không cho chỉnh sửa).
        bool IsReadOnlySubsidiary { get; }
        string ReadOnlySubsidiaryNotice { get; }
        string HeaderTitle { get; }

        // Tab 1: Thông tin chung
        string EmployeeId { get; set; }
        string DisplayName { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay BirthdayText kiểu string bằng Birthday kiểu DateTime?.
        DateTime? Birthday { get; set; }
        string GenderOption { get; set; }
        string CitizenId { get; set; }
        string TaxCode { get; set; }
        string SocialInsuranceNo { get; set; }
        int DependentCount { get; set; }
        string? SelectedDepartmentId { get; set; }
        string? SelectedPositionId { get; set; }
        string EmploymentStatus { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay HireDateText kiểu string bằng HireDate kiểu DateTime?.
        DateTime? HireDate { get; set; }
        string CompanyId { get; }

        ObservableCollection<En_Department> Departments { get; }
        ObservableCollection<En_CompanyPosition> Positions { get; }
        ObservableCollection<string> GenderOptions { get; }
        ObservableCollection<string> EmploymentStatusOptions { get; }

        // Tab 2: Liên hệ & Địa chỉ 3 cấp Việt Nam
        ObservableCollection<En_EmployeeContact> Contacts { get; }
        ObservableCollection<En_EmployeeAddress> Addresses { get; }
        ObservableCollection<En_VnProvince> Provinces { get; }
        ObservableCollection<En_VnDistrict> Districts { get; }
        ObservableCollection<En_VnWard> Wards { get; }
        En_VnProvince? SelectedProvince { get; set; }
        En_VnDistrict? SelectedDistrict { get; set; }
        En_VnWard? SelectedWard { get; set; }

        // Thêm mới: Công khai các ngày của hợp đồng, gia đình, giấy tờ và thử việc để giao diện liên kết với DatePicker.
        /// <summary>Ngày bắt đầu hợp đồng mới.</summary>
        DateTime? NewContractStartDate { get; set; }
        /// <summary>Ngày kết thúc hợp đồng mới; có thể để trống.</summary>
        DateTime? NewContractEndDate { get; set; }
        /// <summary>Hạn nộp giấy tờ mới.</summary>
        DateTime? NewDocDueDate { get; set; }
        /// <summary>Ngày sinh người thân; có thể để trống.</summary>
        DateTime? NewFamilyDob { get; set; }
        /// <summary>Ngày bắt đầu thử việc.</summary>
        DateTime? NewProbStartDate { get; set; }
        /// <summary>Ngày kết thúc thử việc.</summary>
        DateTime? NewProbEndDate { get; set; }

        // Tab 3–8
        ObservableCollection<En_EmployeeFamily> FamilyMembers { get; }
        ObservableCollection<En_EmployeeBankAccount> BankAccounts { get; }
        ObservableCollection<En_EmploymentContract> Contracts { get; }
        ObservableCollection<En_EmployeeRequiredDocument> RequiredDocuments { get; }
        ObservableCollection<En_EmployeeProbationEvaluation> ProbationEvaluations { get; }
        ObservableCollection<En_WorkRegime> WorkRegimes { get; }
        ObservableCollection<En_EmployeeLeaveBalance> LeaveBalances { get; }
        ObservableCollection<En_AttendanceRequest> RecentRequests { get; }

        ICommand BackToListCommand { get; }
        ICommand OpenResumeCommand { get; }
        ICommand SaveEmployeeCommand { get; }
        ICommand SaveContactCommand { get; }
        ICommand AddAddressCommand { get; }
        ICommand AddFamilyCommand { get; }
        ICommand AddBankAccountCommand { get; }
        ICommand AddContractCommand { get; }
        ICommand AddRequiredDocumentCommand { get; }
        ICommand AddProbationCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadForCreateAsync(CancellationToken ct = default);
        Task LoadEmployeeAsync(string employeeId, CancellationToken ct = default);
    }
}
