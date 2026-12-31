// Thêm mới: ViewModel màn hình Theo dõi công việc được giao và Phân công công việc cho cấp quản lý.
using Contellation.Mobile.Services;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Theo dõi công việc được giao (Bảng theo dõi công việc) và tạo giao việc mới cho quản lý.
    /// </summary>
    public sealed class TasksViewModel : MobileViewModelBase
    {
        private readonly MobileHrmApiClient _api;
        private readonly MobileSessionStore _session;

        private bool _showMyTasks = true;
        private string _newTaskTitle = string.Empty;
        private string _newTaskDescription = string.Empty;
        private En_EmployeeProfile? _selectedAssignee;
        private byte _selectedPriority = 2;
        private DateTime _dueDate = DateTime.Today.AddDays(3);

        public TasksViewModel(MobileHrmApiClient api, MobileSessionStore session)
        {
            _api = api;
            _session = session;

            MyTasks = new ObservableCollection<En_TodoTask>();
            Employees = new ObservableCollection<En_EmployeeProfile>();
            PriorityOptions = new ObservableCollection<byte> { 1, 2, 3, 4 };

            RefreshCommand = new Command(async () => await LoadAsync());
            ShowMyTasksCommand = new Command(() => ShowMyTasks = true);
            ShowAssignFormCommand = new Command(() => ShowMyTasks = false);
            CreateTaskCommand = new Command(async () => await CreateTaskAsync());
            StartTaskCommand = new Command<En_TodoTask>(async t => await MoveStageAsync(t, "InProgress"));
            SubmitTestingCommand = new Command<En_TodoTask>(async t => await MoveStageAsync(t, "Testing"));
            CompleteTaskCommand = new Command<En_TodoTask>(async t => await MoveStageAsync(t, "Done"));
        }

        public ObservableCollection<En_TodoTask> MyTasks { get; }
        public ObservableCollection<En_EmployeeProfile> Employees { get; }
        public ObservableCollection<byte> PriorityOptions { get; }

        public bool CanAssignTasks => _session.CanAssignTasks;

        public bool ShowMyTasks
        {
            get => _showMyTasks;
            set
            {
                if (SetProperty(ref _showMyTasks, value))
                {
                    OnPropertyChanged(nameof(ShowAssignForm));
                }
            }
        }

        public bool ShowAssignForm => !_showMyTasks;

        public string NewTaskTitle
        {
            get => _newTaskTitle;
            set => SetProperty(ref _newTaskTitle, value);
        }

        public string NewTaskDescription
        {
            get => _newTaskDescription;
            set => SetProperty(ref _newTaskDescription, value);
        }

        public En_EmployeeProfile? SelectedAssignee
        {
            get => _selectedAssignee;
            set => SetProperty(ref _selectedAssignee, value);
        }

        public byte SelectedPriority
        {
            get => _selectedPriority;
            set => SetProperty(ref _selectedPriority, value);
        }

        public DateTime DueDate
        {
            get => _dueDate;
            set => SetProperty(ref _dueDate, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand ShowMyTasksCommand { get; }
        public ICommand ShowAssignFormCommand { get; }
        public ICommand CreateTaskCommand { get; }
        public ICommand StartTaskCommand { get; }
        public ICommand SubmitTestingCommand { get; }
        public ICommand CompleteTaskCommand { get; }

        public async Task LoadAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                OnPropertyChanged(nameof(CanAssignTasks));

                List<En_TodoTask> tasks = await _api.GetTasksAsync(_session.EmployeeId);
                MyTasks.Clear();
                foreach (En_TodoTask task in tasks)
                {
                    MyTasks.Add(task);
                }

                if (CanAssignTasks && Employees.Count == 0)
                {
                    try
                    {
                        List<En_EmployeeProfile> emps = await _api.GetEmployeesAsync();
                        foreach (En_EmployeeProfile e in emps)
                        {
                            Employees.Add(e);
                        }

                        SelectedAssignee ??= Employees.FirstOrDefault();
                    }
                    catch
                    {
                        // Bỏ qua nếu tài khoản không có quyền đọc danh sách toàn bộ nhân sự.
                    }
                }

                SetStatus($"Có {MyTasks.Count} công việc đang theo dõi.");
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được danh sách công việc: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task MoveStageAsync(En_TodoTask? task, string targetStatus)
        {
            if (task == null || IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                string message = await _api.TransitionTaskStageAsync(task.TaskId, targetStatus, "Cập nhật từ ứng dụng Mobile");
                SetStatus(message, isError: false);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                SetStatus($"Không cập nhật được trạng thái: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CreateTaskAsync()
        {
            if (IsBusy)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(NewTaskTitle))
            {
                SetStatus("Vui lòng nhập tiêu đề công việc.", isError: true);
                return;
            }

            if (SelectedAssignee == null)
            {
                SetStatus("Vui lòng chọn nhân sự nhận việc.", isError: true);
                return;
            }

            try
            {
                IsBusy = true;
                En_CreateTodoTaskRequest request = new()
                {
                    TaskCode = $"MOB-{DateTime.Now:yyMMddHHmmss}",
                    Title = NewTaskTitle.Trim(),
                    Description = string.IsNullOrWhiteSpace(NewTaskDescription) ? null : NewTaskDescription.Trim(),
                    AssignedByEmployeeId = _session.EmployeeId ?? _session.Username,
                    AssignedToEmployeeId = SelectedAssignee.IdEmployee,
                    Priority = SelectedPriority,
                    StartDate = DateTime.Today,
                    DueDate = DueDate
                };

                string message = await _api.CreateTaskAsync(request);
                NewTaskTitle = string.Empty;
                NewTaskDescription = string.Empty;
                SetStatus(message, isError: false);
                ShowMyTasks = true;
                await LoadAsync();
            }
            catch (Exception ex)
            {
                SetStatus($"Không phân công được công việc: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
