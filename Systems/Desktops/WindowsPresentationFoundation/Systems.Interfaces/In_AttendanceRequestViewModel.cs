// Thêm mới: Giao diện ViewModel màn hình 03.3 Đơn từ chấm công & Số dư phép năm.
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 03.3 Đơn từ &amp; Phép năm.
    /// </summary>
    public interface In_AttendanceRequestViewModel
    {
        bool IsLoading { get; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        bool CanCreate { get; }
        bool CanApprove { get; }
        // Thêm mới: Mã công ty đang làm việc để ẩn nút Duyệt/Từ chối với đơn từ thuộc công ty con.
        string ActiveCompanyId { get; }

        string FilterRequestType { get; set; }
        string FilterStatus { get; set; }

        // Form tạo đơn mới
        string? NewEmployeeId { get; set; }
        string NewRequestType { get; set; }
        string NewLeaveTypeId { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewFromDateTimeText kiểu string bằng NewFromDateTime kiểu DateTime?.
        DateTime? NewFromDateTime { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewToDateTimeText kiểu string bằng NewToDateTime kiểu DateTime?.
        DateTime? NewToDateTime { get; set; }
        string NewDurationHoursText { get; set; }
        string NewTotalDaysText { get; set; }
        string NewLocation { get; set; }
        string NewReason { get; set; }
        string ApprovalNote { get; set; }

        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<string> RequestTypeOptions { get; }
        ObservableCollection<string> FilterRequestTypeOptions { get; }
        ObservableCollection<string> FilterStatusOptions { get; }
        ObservableCollection<string> LeaveTypeOptions { get; }
        ObservableCollection<En_EmployeeLeaveBalance> LeaveBalances { get; }
        ObservableCollection<En_AttendanceRequest> Requests { get; }

        ICommand RefreshCommand { get; }
        ICommand SubmitRequestCommand { get; }
        ICommand ApproveRequestCommand { get; }
        ICommand RejectRequestCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
