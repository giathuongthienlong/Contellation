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
        string FromDateText { get; set; }
        string ToDateText { get; set; }

        // Form phân ca & chấm công nhanh
        string? AssignEmployeeId { get; set; }
        string? AssignShiftId { get; set; }
        string AssignWorkDateText { get; set; }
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
