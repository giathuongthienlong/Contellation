// Thêm mới: ViewModel màn hình 04.1 To-do Kanban kết nối API thật (tạo nhiệm vụ, chuyển bước 3 giai đoạn, đánh giá, bình luận, đa công ty chỉ xem công ty con).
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
    /// <summary>ViewModel điều phối màn hình 04.1 To-do Kanban.</summary>
    public sealed class TodoKanbanViewModel : OnChanged, In_TodoKanbanViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private readonly List<En_TodoTask> _allTasks = new();
        private bool _isLoading;
        private bool _canCreate = true;
        private bool _canUpdate = true;
        private bool _canApprove = true;

        private string _searchKeyword = string.Empty;
        private En_Department? _filterDepartment;
        private En_EmployeeProfile? _filterEmployee;

        private string _newTaskCode = string.Empty;
        private string _newTitle = string.Empty;
        private string _newDescription = string.Empty;
        private En_EmployeeProfile? _newAssignedTo;
        private En_Department? _newAssignedDepartment;
        private byte _newPriority = 2;
        private string _newWeightText = "1.0";
        // Sửa: Đổi NewDueDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newDueDate = DateTime.Today.AddDays(7);

        private En_TodoTask? _selectedTask;
        private string _stageNote = string.Empty;
        private string _testResultText = "Pass";
        private string _evalScoreText = "8.5";
        private string _evalComment = string.Empty;
        private string _newCommentText = string.Empty;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public bool CanUpdate { get => _canUpdate; private set => SetProperty(ref _canUpdate, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public string SearchKeyword { get => _searchKeyword; set { if (SetProperty(ref _searchKeyword, value)) RebuildColumns(); } }
        public En_Department? FilterDepartment { get => _filterDepartment; set { if (SetProperty(ref _filterDepartment, value)) RebuildColumns(); } }
        public En_EmployeeProfile? FilterEmployee { get => _filterEmployee; set { if (SetProperty(ref _filterEmployee, value)) RebuildColumns(); } }

        public int AssignedCount => AssignedTasks.Count;
        public int TestingCount => TestingTasks.Count;
        public int CompletedCount => CompletedTasks.Count;
        public int LateCount => _allTasks.Count(t => t.IsLate);

        public ObservableCollection<En_Department> Departments { get; } = new();
        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<En_TodoTask> AssignedTasks { get; } = new();
        public ObservableCollection<En_TodoTask> TestingTasks { get; } = new();
        public ObservableCollection<En_TodoTask> CompletedTasks { get; } = new();

        public string NewTaskCode { get => _newTaskCode; set => SetProperty(ref _newTaskCode, value); }
        public string NewTitle { get => _newTitle; set => SetProperty(ref _newTitle, value); }
        public string NewDescription { get => _newDescription; set => SetProperty(ref _newDescription, value); }
        public En_EmployeeProfile? NewAssignedTo { get => _newAssignedTo; set => SetProperty(ref _newAssignedTo, value); }
        public En_Department? NewAssignedDepartment { get => _newAssignedDepartment; set => SetProperty(ref _newAssignedDepartment, value); }
        public byte NewPriority { get => _newPriority; set => SetProperty(ref _newPriority, value); }
        public string NewWeightText { get => _newWeightText; set => SetProperty(ref _newWeightText, value); }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewDueDateText bằng NewDueDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewDueDate { get => _newDueDate; set => SetProperty(ref _newDueDate, value); }

        public En_TodoTask? SelectedTask
        {
            get => _selectedTask;
            set
            {
                if (SetProperty(ref _selectedTask, value))
                    RaiseDetailFlags();
            }
        }

        // Thêm mới: Kiểm tra nhiệm vụ đang mở có thuộc công ty đang làm việc không (công ty mẹ chỉ xem công ty con).
        public bool IsSelectedTaskWritable => SelectedTask is not null
            && (string.IsNullOrWhiteSpace(SelectedTask.CompanyId)
                || string.Equals(SelectedTask.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase));

        public bool CanTransitionToTesting => IsSelectedTaskWritable && CanUpdate
            && string.Equals(SelectedTask?.Status, "Assigned", StringComparison.OrdinalIgnoreCase);

        public bool CanTransitionToCompleted => IsSelectedTaskWritable && CanUpdate
            && string.Equals(SelectedTask?.Status, "Testing", StringComparison.OrdinalIgnoreCase);

        public bool CanReturnToAssigned => IsSelectedTaskWritable && CanUpdate
            && string.Equals(SelectedTask?.Status, "Testing", StringComparison.OrdinalIgnoreCase);

        public string StageNote { get => _stageNote; set => SetProperty(ref _stageNote, value); }
        public string TestResultText { get => _testResultText; set => SetProperty(ref _testResultText, value); }
        public string EvalScoreText { get => _evalScoreText; set => SetProperty(ref _evalScoreText, value); }
        public string EvalComment { get => _evalComment; set => SetProperty(ref _evalComment, value); }
        public string NewCommentText { get => _newCommentText; set => SetProperty(ref _newCommentText, value); }
        public ObservableCollection<En_TodoTaskComment> TaskComments { get; } = new();
        public ObservableCollection<En_TodoTaskHistory> TaskHistory { get; } = new();

        public ICommand RefreshCommand { get; }
        public ICommand OpenCreateDialogCommand { get; }
        public ICommand CreateTaskCommand { get; }
        public ICommand OpenDetailDialogCommand { get; }
        public ICommand MoveToTestingCommand { get; }
        public ICommand MoveToCompletedCommand { get; }
        public ICommand ReturnToAssignedCommand { get; }
        public ICommand EvaluateTaskCommand { get; }
        public ICommand AddCommentCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public TodoKanbanViewModel(
            In_HrmApiClient apiClient,
            In_HrmSessionStore session,
            In_HrmDialogService dialog,
            In_ToastService toast)
        {
            _apiClient = apiClient;
            _session = session;
            _dialog = dialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(async _ => await LoadAsync());
            OpenCreateDialogCommand = new RelayCommand<object>(_ => OpenCreateDialog());
            CreateTaskCommand = new RelayCommand<object>(async _ => await CreateTaskAsync());
            OpenDetailDialogCommand = new RelayCommand<object>(async p => { if (p is En_TodoTask t) await OpenDetailDialogAsync(t); });
            MoveToTestingCommand = new RelayCommand<object>(async _ => await TransitionAsync("Testing"));
            MoveToCompletedCommand = new RelayCommand<object>(async _ => await TransitionAsync("Completed"));
            ReturnToAssignedCommand = new RelayCommand<object>(async _ => await TransitionAsync("Assigned"));
            EvaluateTaskCommand = new RelayCommand<object>(async _ => await EvaluateAsync());
            AddCommentCommand = new RelayCommand<object>(async _ => await AddCommentAsync());
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            CanCreate = menuItem?.CanCreate ?? true;
            CanUpdate = menuItem?.CanUpdate ?? true;
            CanApprove = menuItem?.CanApprove ?? true;
            RaiseDetailFlags();
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            OnPropertyChanged(nameof(ActiveCompanyId));
            try
            {
                var deptsTask = _apiClient.GetDepartmentsAsync(ct);
                var empsTask = _apiClient.GetEmployeesAsync(ct);
                var tasksTask = _apiClient.GetTasksAsync(null, null, null, ct);
                await Task.WhenAll(deptsTask, empsTask, tasksTask);

                Departments.Clear();
                foreach (En_Department d in deptsTask.Result) Departments.Add(d);

                Employees.Clear();
                foreach (En_EmployeeProfile e in empsTask.Result) Employees.Add(e);

                _allTasks.Clear();
                _allTasks.AddRange(tasksTask.Result);
                RebuildColumns();
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Error(ex.Message, "04.1 Bảng theo dõi công việc");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void RebuildColumns()
        {
            AssignedTasks.Clear();
            TestingTasks.Clear();
            CompletedTasks.Clear();

            string kw = (SearchKeyword ?? string.Empty).Trim();
            foreach (En_TodoTask t in _allTasks)
            {
                if (FilterDepartment is not null && !string.Equals(t.AssignedDepartmentId, FilterDepartment.Id, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (FilterEmployee is not null && !string.Equals(t.AssignedToEmployeeId, FilterEmployee.IdEmployee, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrWhiteSpace(kw)
                    && !(t.Title?.Contains(kw, StringComparison.OrdinalIgnoreCase) == true
                         || t.TaskCode?.Contains(kw, StringComparison.OrdinalIgnoreCase) == true
                         || t.AssignedToName?.Contains(kw, StringComparison.OrdinalIgnoreCase) == true))
                    continue;

                if (string.Equals(t.Status, "Testing", StringComparison.OrdinalIgnoreCase))
                    TestingTasks.Add(t);
                else if (string.Equals(t.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                    CompletedTasks.Add(t);
                else
                    AssignedTasks.Add(t);
            }

            OnPropertyChanged(nameof(AssignedCount));
            OnPropertyChanged(nameof(TestingCount));
            OnPropertyChanged(nameof(CompletedCount));
            OnPropertyChanged(nameof(LateCount));
        }

        private void OpenCreateDialog()
        {
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            if (!CanCreate) { _toast.Warning("Bạn không có quyền tạo công việc.", "04.1 Bảng theo dõi công việc"); return; }
            NewTaskCode = $"TSK-{DateTime.Now:MMddHHmm}";
            NewTitle = string.Empty;
            NewDescription = string.Empty;
            NewAssignedTo = Employees.FirstOrDefault(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Employees.FirstOrDefault();
            NewAssignedDepartment = Departments.FirstOrDefault(d => string.Equals(d.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Departments.FirstOrDefault();
            NewPriority = 2;
            NewWeightText = "1.0";
            // Sửa: Đặt lại NewDueDate bằng DateTime thay cho chuỗi.
            NewDueDate = DateTime.Today.AddDays(7);
            _dialog.ShowDialog(this, "TodoTaskCreateDialogTemplate", width: 640, maxHeight: 680);
        }

        private async Task CreateTaskAsync()
        {
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            if (string.IsNullOrWhiteSpace(NewTitle)) { _toast.Warning("Vui lòng nhập tiêu đề công việc.", "04.1 Bảng theo dõi công việc"); return; }
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            if (NewAssignedTo is null && NewAssignedDepartment is null) { _toast.Warning("Vui lòng chọn nhân sự hoặc phòng ban nhận việc.", "04.1 Bảng theo dõi công việc"); return; }

            decimal weight = decimal.TryParse(NewWeightText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal w) && w > 0 ? w : 1m;
            // Sửa: Lấy hạn hoàn thành từ DatePicker và kiểm tra không trước ngày bắt đầu.
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            if (!NewDueDate.HasValue) { _toast.Error("Vui lòng chọn hạn hoàn thành.", "04.1 Bảng theo dõi công việc"); return; }
            DateTime? dueDate = NewDueDate?.Date;
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            if (dueDate!.Value.Date < DateTime.Today) { _toast.Error("Hạn hoàn thành không được trước ngày bắt đầu là hôm nay.", "04.1 Bảng theo dõi công việc"); return; }
            string actorId = ResolveActorEmployeeId();

            try
            {
                var req = new En_TodoTask
                {
                    TaskCode = string.IsNullOrWhiteSpace(NewTaskCode) ? $"TSK-{DateTime.Now:MMddHHmm}" : NewTaskCode.Trim(),
                    Title = NewTitle.Trim(),
                    Description = NewDescription?.Trim(),
                    AssignedByEmployeeId = actorId,
                    AssignedToEmployeeId = NewAssignedTo?.IdEmployee,
                    AssignedDepartmentId = NewAssignedDepartment?.Id,
                    HierarchyLevel = 1,
                    Priority = NewPriority,
                    Weight = weight,
                    StartDate = DateTime.Today,
                    DueDate = dueDate
                };
                await _apiClient.CreateTaskAsync(req);
                _dialog.CloseActiveDialog();
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Success("Đã tạo công việc mới thành công.", "04.1 Bảng theo dõi công việc");
                await LoadAsync();
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Error(ex.Message, "04.1 Bảng theo dõi công việc");
            }
        }

        private async Task OpenDetailDialogAsync(En_TodoTask task)
        {
            SelectedTask = task;
            StageNote = string.Empty;
            TestResultText = string.IsNullOrWhiteSpace(task.TestResult) ? "Pass" : task.TestResult;
            EvalScoreText = task.Score10?.ToString("0.##", CultureInfo.InvariantCulture) ?? "8.5";
            EvalComment = task.EvaluationComment ?? string.Empty;
            NewCommentText = string.Empty;
            TaskComments.Clear();
            TaskHistory.Clear();
            _dialog.ShowDialog(this, "TodoTaskDetailDialogTemplate", width: 780, maxHeight: 740);

            try
            {
                var cTask = _apiClient.GetTaskCommentsAsync(task.TaskId);
                var hTask = _apiClient.GetTaskHistoryAsync(task.TaskId);
                await Task.WhenAll(cTask, hTask);
                foreach (En_TodoTaskComment c in cTask.Result) TaskComments.Add(c);
                foreach (En_TodoTaskHistory h in hTask.Result) TaskHistory.Add(h);
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Warning(ex.Message, "04.1 Bảng theo dõi công việc");
            }
        }

        private async Task TransitionAsync(string targetStatus)
        {
            if (SelectedTask is null || !IsSelectedTaskWritable) return;
            try
            {
                string actorId = ResolveActorEmployeeId();
                var req = new En_UpdateTaskStageRequest
                {
                    TargetStatus = targetStatus,
                    ChangedByEmployeeId = actorId,
                    TesterEmployeeId = targetStatus == "Testing" || targetStatus == "Completed" ? actorId : null,
                    TestResult = targetStatus == "Completed" ? TestResultText : null,
                    Note = string.IsNullOrWhiteSpace(StageNote) ? $"Chuyển trạng thái sang {Services.HrmTaskStatusText.Get(targetStatus)}" : StageNote.Trim()
                };
                await _apiClient.TransitionTaskStageAsync(SelectedTask.TaskId, req);
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Success($"Đã chuyển công việc sang trạng thái {Services.HrmTaskStatusText.Get(targetStatus)}.", "04.1 Bảng theo dõi công việc");
                _dialog.CloseActiveDialog();
                await LoadAsync();
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Error(ex.Message, "04.1 Bảng theo dõi công việc");
            }
        }

        private async Task EvaluateAsync()
        {
            if (SelectedTask is null || !IsSelectedTaskWritable) return;
            if (!decimal.TryParse(EvalScoreText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal score) || score < 0 || score > 10)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Warning("Điểm đánh giá phải từ 0 đến 10.", "04.1 Bảng theo dõi công việc");
                return;
            }
            try
            {
                var req = new En_EvaluateTaskRequest
                {
                    Score10 = score,
                    EvaluatedByEmployeeId = ResolveActorEmployeeId(),
                    EvaluationComment = EvalComment?.Trim()
                };
                await _apiClient.EvaluateTaskAsync(SelectedTask.TaskId, req);
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Success("Đã lưu đánh giá công việc.", "04.1 Bảng theo dõi công việc");
                _dialog.CloseActiveDialog();
                await LoadAsync();
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Error(ex.Message, "04.1 Bảng theo dõi công việc");
            }
        }

        private async Task AddCommentAsync()
        {
            if (SelectedTask is null || !IsSelectedTaskWritable || string.IsNullOrWhiteSpace(NewCommentText)) return;
            try
            {
                var req = new En_TodoTaskComment
                {
                    TaskId = SelectedTask.TaskId,
                    IdEmployee = ResolveActorEmployeeId(),
                    Content = NewCommentText.Trim()
                };
                await _apiClient.AddTaskCommentAsync(SelectedTask.TaskId, req);
                NewCommentText = string.Empty;
                var list = await _apiClient.GetTaskCommentsAsync(SelectedTask.TaskId);
                TaskComments.Clear();
                foreach (En_TodoTaskComment c in list) TaskComments.Add(c);
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Success("Đã gửi bình luận.", "04.1 Bảng theo dõi công việc");
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Error(ex.Message, "04.1 Bảng theo dõi công việc");
            }
        }

        private string ResolveActorEmployeeId()
        {
            if (!string.IsNullOrWhiteSpace(_session.EmployeeId)) return _session.EmployeeId!;
            return Employees.FirstOrDefault(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase))?.IdEmployee
                ?? Employees.FirstOrDefault()?.IdEmployee
                ?? "NVA001";
        }

        private void RaiseDetailFlags()
        {
            OnPropertyChanged(nameof(IsSelectedTaskWritable));
            OnPropertyChanged(nameof(CanTransitionToTesting));
            OnPropertyChanged(nameof(CanTransitionToCompleted));
            OnPropertyChanged(nameof(CanReturnToAssigned));
        }
    }
}
