// Thêm mới: Giao diện ViewModel màn hình 03.2 Phân ca nhân sự & Chấm công chi tiết (tuân thủ trạng thái khóa kỳ công).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 03.2 Phân ca &amp; Chấm công chi tiết.
    /// </summary>
    public interface In_ScheduleAttendanceViewModel
    {
        bool IsLoading { get; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        bool IsCurrentPeriodLocked { get; }
        string PeriodLockBanner { get; }
        bool CanWrite { get; }
        bool CanApprove { get; }
        int SelectedTabIndex { get; set; }

        string? FilterEmployeeId { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay FromDateText kiểu string bằng FromDate kiểu DateTime?.
        DateTime? FromDate { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay ToDateText kiểu string bằng ToDate kiểu DateTime?.
        DateTime? ToDate { get; set; }

        // Form phân ca & chấm công nhanh
        string? AssignEmployeeId { get; set; }
        string? AssignShiftId { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay AssignWorkDateText kiểu string bằng AssignWorkDate kiểu DateTime?.
        DateTime? AssignWorkDate { get; set; }
        bool AssignIsDayOff { get; set; }
        string AssignNote { get; set; }

        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<En_WorkShift> Shifts { get; }
        ObservableCollection<En_AttendancePeriod> Periods { get; }
        En_AttendancePeriod? SelectedPeriod { get; set; }
        ObservableCollection<En_EmployeeShiftSchedule> Schedules { get; }
        ObservableCollection<En_AttendanceDetail> AttendanceRows { get; }

        ICommand RefreshCommand { get; }
        ICommand AssignScheduleCommand { get; }
        ICommand CheckInCommand { get; }
        ICommand CheckOutCommand { get; }
        ICommand LockPeriodCommand { get; }
        ICommand UnlockPeriodCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
