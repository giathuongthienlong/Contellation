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

        // Sửa: Tab 2 dùng địa chỉ 2 cấp Việt Nam (Tỉnh/Thành phố -> Phường/Xã).
        ObservableCollection<En_EmployeeContact> Contacts { get; }
        ObservableCollection<En_EmployeeAddress> Addresses { get; }
        // Sửa: Giữ tên thuộc tính cũ, đánh dấu lỗi thời vì giao diện đã chuyển sang 2 cấp.
        [System.Obsolete("Dùng Provinces2025.")]
        ObservableCollection<En_VnProvince> Provinces { get; }
        // Sửa: Giữ tên thuộc tính cũ, đánh dấu lỗi thời vì giao diện đã chuyển sang 2 cấp.
        [System.Obsolete("Dùng Provinces2025 và Wards2025.")]
        ObservableCollection<En_VnDistrict> Districts { get; }
        // Sửa: Giữ tên thuộc tính cũ, đánh dấu lỗi thời vì giao diện đã chuyển sang 2 cấp.
        [System.Obsolete("Dùng Wards2025.")]
        ObservableCollection<En_VnWard> Wards { get; }
        // Sửa: Giữ tên thuộc tính cũ, đánh dấu lỗi thời vì giao diện đã chuyển sang 2 cấp.
        [System.Obsolete("Dùng SelectedProvince2025.")]
        En_VnProvince? SelectedProvince { get; set; }
        // Sửa: Giữ tên thuộc tính cũ, đánh dấu lỗi thời vì giao diện đã chuyển sang 2 cấp.
        [System.Obsolete("Dùng SelectedProvince2025 và SelectedWard2025.")]
        En_VnDistrict? SelectedDistrict { get; set; }
        // Sửa: Giữ tên thuộc tính cũ, đánh dấu lỗi thời vì giao diện đã chuyển sang 2 cấp.
        [System.Obsolete("Dùng SelectedWard2025.")]
        En_VnWard? SelectedWard { get; set; }

        // Thêm mới: Hai cấp địa chỉ áp dụng từ 01/07/2025.
        /// <summary>Danh sách 34 Tỉnh/Thành phố mới.</summary>
        ObservableCollection<En_VnProvince2025> Provinces2025 { get; }
        /// <summary>Danh sách Phường/Xã/Đặc khu của Tỉnh/Thành phố mới đang chọn.</summary>
        ObservableCollection<En_VnWard2025> Wards2025 { get; }
        /// <summary>Tỉnh/Thành phố mới đang chọn.</summary>
        En_VnProvince2025? SelectedProvince2025 { get; set; }
        /// <summary>Phường/Xã/Đặc khu mới đang chọn.</summary>
        En_VnWard2025? SelectedWard2025 { get; set; }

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
