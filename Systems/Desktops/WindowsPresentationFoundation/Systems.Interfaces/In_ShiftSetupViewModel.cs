// Thêm mới: Giao diện ViewModel màn hình 03.1 Cấu hình Ca làm việc (Hành chính, Part-time, Ca gãy kèm khung giờ).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện ViewModel cho màn hình 03.1 Cấu hình Ca làm việc và Chế độ công.
    /// </summary>
    public interface In_ShiftSetupViewModel
    {
        bool IsLoading { get; }
        bool HasStatusMessage { get; set; }
        string StatusMessage { get; }
        bool IsErrorStatus { get; }
        bool CanCreate { get; }
        string? FilterShiftTypeId { get; set; }
        ObservableCollection<En_ShiftType> ShiftTypes { get; }
        ObservableCollection<En_WorkShift> WorkShifts { get; }
        ObservableCollection<En_WorkRegime> WorkRegimes { get; }
        En_WorkShift? SelectedShift { get; set; }

        // Form tạo ca mới
        string NewShiftCode { get; set; }
        string NewShiftName { get; set; }
        string? NewShiftTypeId { get; set; }
        string NewStartTimeText { get; set; }
        string NewEndTimeText { get; set; }
        string NewStandardHoursText { get; set; }
        string NewWorkDayCreditText { get; set; }
        string NewGraceLateText { get; set; }
        string NewGraceEarlyText { get; set; }
        bool NewIsOvernight { get; set; }
        ObservableCollection<In_ShiftSegmentDraft> DraftSegments { get; }

        ICommand RefreshCommand { get; }
        ICommand AddSegmentCommand { get; }
        ICommand RemoveSegmentCommand { get; }
        ICommand CreateShiftCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
