// Thêm mới: Giao diện ViewModel màn hình 04.1 To-do Kanban (luồng 3 bước Assigned -> Testing -> Completed).
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    /// <summary>Giao diện ViewModel màn hình 04.1 To-do Kanban.</summary>
    public interface In_TodoKanbanViewModel
    {
        bool IsLoading { get; }
        bool CanCreate { get; }
        bool CanUpdate { get; }
        bool CanApprove { get; }
        string ActiveCompanyId { get; }

        string SearchKeyword { get; set; }
        En_Department? FilterDepartment { get; set; }
        En_EmployeeProfile? FilterEmployee { get; set; }

        int AssignedCount { get; }
        int TestingCount { get; }
        int CompletedCount { get; }
        int LateCount { get; }

        ObservableCollection<En_Department> Departments { get; }
        ObservableCollection<En_EmployeeProfile> Employees { get; }
        ObservableCollection<En_TodoTask> AssignedTasks { get; }
        ObservableCollection<En_TodoTask> TestingTasks { get; }
        ObservableCollection<En_TodoTask> CompletedTasks { get; }

        // Form tạo nhiệm vụ (Dialog)
        string NewTaskCode { get; set; }
        string NewTitle { get; set; }
        string NewDescription { get; set; }
        En_EmployeeProfile? NewAssignedTo { get; set; }
        En_Department? NewAssignedDepartment { get; set; }
        byte NewPriority { get; set; }
        string NewWeightText { get; set; }
        /// <summary>Giá trị ngày giờ có thể để trống, dùng cho bộ chọn ngày.</summary>
        // Sửa: Thay NewDueDateText kiểu string bằng NewDueDate kiểu DateTime?.
        DateTime? NewDueDate { get; set; }

        // Chi tiết / Chuyển bước / Đánh giá / Bình luận (Dialog)
        En_TodoTask? SelectedTask { get; set; }
        bool IsSelectedTaskWritable { get; }
        bool CanTransitionToTesting { get; }
        bool CanTransitionToCompleted { get; }
        bool CanReturnToAssigned { get; }
        string StageNote { get; set; }
        string TestResultText { get; set; }
        string EvalScoreText { get; set; }
        string EvalComment { get; set; }
        string NewCommentText { get; set; }
        ObservableCollection<En_TodoTaskComment> TaskComments { get; }
        ObservableCollection<En_TodoTaskHistory> TaskHistory { get; }

        ICommand RefreshCommand { get; }
        ICommand OpenCreateDialogCommand { get; }
        ICommand CreateTaskCommand { get; }
        ICommand OpenDetailDialogCommand { get; }
        ICommand MoveToTestingCommand { get; }
        ICommand MoveToCompletedCommand { get; }
        ICommand ReturnToAssignedCommand { get; }
        ICommand EvaluateTaskCommand { get; }
        ICommand AddCommentCommand { get; }
        ICommand CloseDialogCommand { get; }

        void ApplyPermissions(In_SidebarNavItem? menuItem);
        Task LoadAsync(CancellationToken ct = default);
    }
}
