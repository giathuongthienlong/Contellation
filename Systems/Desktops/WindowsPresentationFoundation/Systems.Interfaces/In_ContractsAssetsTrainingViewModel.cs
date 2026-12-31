// Thêm mới: Giao diện ViewModel màn hình 05.3 Hợp đồng · Tài sản · Đào tạo.
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 05.3 Hợp đồng · Tài sản · Đào tạo.</summary>
    public interface In_ContractsAssetsTrainingViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        string ActiveCompanyId { get; }

        int TotalContracts { get; }
        int ExpiringContracts { get; }
        int TotalAssets { get; }
        int TotalCourses { get; }

        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<En_EmploymentContract> Contracts { get; }
        ObservableCollection<En_CompanyAsset> Assets { get; }
        ObservableCollection<En_EmployeeAssetAssignment> AssetAssignments { get; }
        ObservableCollection<En_TrainingCourse> Courses { get; }
        ObservableCollection<En_TrainingEnrollment> Enrollments { get; }

        // Form tạo hợp đồng
        En_EmployeeProfile? NewContractEmployee { get; set; }
        string NewContractNumber { get; set; }
        string NewContractType { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewContractStartText kiểu string bằng NewContractStartDate kiểu DateTime?.
        DateTime? NewContractStartDate { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewContractEndText kiểu string bằng NewContractEndDate kiểu DateTime?.
        DateTime? NewContractEndDate { get; set; }
        string NewContractSalaryText { get; set; }
        ObservableCollection<string> ContractTypeOptions { get; }

        // Form tạo tài sản & cấp phát
        string NewAssetCode { get; set; }
        string NewAssetName { get; set; }
        string NewAssetCategory { get; set; }
        string NewAssetSerial { get; set; }
        En_CompanyAsset? AssignAssetItem { get; set; }
        En_EmployeeProfile? AssignEmployee { get; set; }
        string AssignCondition { get; set; }

        // Form tạo khóa học & ghi danh
        string NewCourseCode { get; set; }
        string NewCourseName { get; set; }
        string NewCourseTrainer { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewCourseStartText kiểu string bằng NewCourseStartDate kiểu DateTime?.
        DateTime? NewCourseStartDate { get; set; }
        En_TrainingCourse? EnrollCourse { get; set; }
        En_EmployeeProfile? EnrollEmployee { get; set; }

        ICommand RefreshCommand { get; }
        ICommand OpenCreateContractDialogCommand { get; }
        ICommand CreateContractCommand { get; }
        ICommand OpenCreateAssetDialogCommand { get; }
        ICommand CreateAssetCommand { get; }
        ICommand OpenAssignAssetDialogCommand { get; }
        ICommand AssignAssetCommand { get; }
        ICommand OpenCreateCourseDialogCommand { get; }
        ICommand CreateCourseCommand { get; }
        ICommand OpenEnrollDialogCommand { get; }
        ICommand EnrollCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
