// Thêm mới: ViewModel màn hình 05.2 Khen thưởng kết nối /api/hrm/rewards và /api/hrm/rewards/types.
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
    /// <summary>ViewModel điều phối màn hình 05.2 Khen thưởng.</summary>
    public sealed class RewardsViewModel : OnChanged, In_RewardsViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _canCreate = true;
        private bool _canApprove = true;

        private En_EmployeeProfile? _newRewardEmployee;
        private En_RewardType? _newRewardType;
        // Sửa: Đổi NewRewardDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newRewardDate = DateTime.Today;
        private string _newRewardBonusText = "1000000";
        private string _newRewardKpiText = "1.0";
        private string _newRewardReason = string.Empty;

        private string _newTypeCode = string.Empty;
        private string _newTypeName = string.Empty;
        private string _newTypeBonusText = "1000000";
        private string _newTypeKpiText = "1.0";

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public int TotalRewards => Rewards.Count;
        public int ApprovedRewards => Rewards.Count(r => string.Equals(r.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase));
        public decimal TotalBonusAmount => Rewards.Sum(r => r.BonusAmount);

        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<En_RewardType> RewardTypes { get; } = new();
        public ObservableCollection<En_EmployeeReward> Rewards { get; } = new();

        public En_EmployeeProfile? NewRewardEmployee { get => _newRewardEmployee; set => SetProperty(ref _newRewardEmployee, value); }
        public En_RewardType? NewRewardType
        {
            get => _newRewardType;
            set
            {
                if (SetProperty(ref _newRewardType, value) && value is not null)
                {
                    NewRewardBonusText = value.DefaultBonusAmount.ToString("0", CultureInfo.InvariantCulture);
                    NewRewardKpiText = value.DefaultKpiBonusPoints.ToString("0.##", CultureInfo.InvariantCulture);
                }
            }
        }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewRewardDateText bằng NewRewardDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewRewardDate { get => _newRewardDate; set => SetProperty(ref _newRewardDate, value); }
        public string NewRewardBonusText { get => _newRewardBonusText; set => SetProperty(ref _newRewardBonusText, value); }
        public string NewRewardKpiText { get => _newRewardKpiText; set => SetProperty(ref _newRewardKpiText, value); }
        public string NewRewardReason { get => _newRewardReason; set => SetProperty(ref _newRewardReason, value); }

        public string NewTypeCode { get => _newTypeCode; set => SetProperty(ref _newTypeCode, value); }
        public string NewTypeName { get => _newTypeName; set => SetProperty(ref _newTypeName, value); }
        public string NewTypeBonusText { get => _newTypeBonusText; set => SetProperty(ref _newTypeBonusText, value); }
        public string NewTypeKpiText { get => _newTypeKpiText; set => SetProperty(ref _newTypeKpiText, value); }

        public ICommand RefreshCommand { get; }
        public ICommand OpenCreateRewardDialogCommand { get; }
        public ICommand CreateRewardCommand { get; }
        public ICommand ApproveRewardCommand { get; }
        public ICommand RejectRewardCommand { get; }
        public ICommand OpenCreateTypeDialogCommand { get; }
        public ICommand CreateTypeCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public RewardsViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmDialogService dialog, In_ToastService toast)
        {
            _apiClient = apiClient;
            _session = session;
            _dialog = dialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(async _ => await LoadAsync());
            OpenCreateRewardDialogCommand = new RelayCommand<object>(_ => OpenCreateRewardDialog());
            CreateRewardCommand = new RelayCommand<object>(async _ => await CreateRewardAsync());
            ApproveRewardCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeReward r) await ApproveAsync(r.Id, true); });
            RejectRewardCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeReward r) await ApproveAsync(r.Id, false); });
            OpenCreateTypeDialogCommand = new RelayCommand<object>(_ => OpenCreateTypeDialog());
            CreateTypeCommand = new RelayCommand<object>(async _ => await CreateTypeAsync());
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            CanCreate = menuItem?.CanCreate ?? true;
            CanApprove = menuItem?.CanApprove ?? true;
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            OnPropertyChanged(nameof(ActiveCompanyId));
            try
            {
                var empT = _apiClient.GetEmployeesAsync(ct);
                var typT = _apiClient.GetRewardTypesAsync(ct);
                var rewT = _apiClient.GetRewardsAsync(null, 100, ct);
                await Task.WhenAll(empT, typT, rewT);

                Employees.Clear(); foreach (var e in empT.Result) Employees.Add(e);
                RewardTypes.Clear(); foreach (var t in typT.Result) RewardTypes.Add(t);
                Rewards.Clear(); foreach (var r in rewT.Result) Rewards.Add(r);
                OnPropertyChanged(nameof(TotalRewards));
                OnPropertyChanged(nameof(ApprovedRewards));
                OnPropertyChanged(nameof(TotalBonusAmount));
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.2 Khen thưởng"); }
            finally { IsLoading = false; }
        }

        private void OpenCreateRewardDialog()
        {
            NewRewardEmployee = Employees.FirstOrDefault(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Employees.FirstOrDefault();
            NewRewardType = RewardTypes.FirstOrDefault(t => string.Equals(t.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? RewardTypes.FirstOrDefault();
            // Sửa: Đặt lại NewRewardDate bằng DateTime thay cho chuỗi.
            NewRewardDate = DateTime.Today;
            NewRewardReason = string.Empty;
            _dialog.ShowDialog(this, "RewardCreateDialogTemplate", 600, 520);
        }

        private async Task CreateRewardAsync()
        {
            if (NewRewardEmployee is null || NewRewardType is null) { _toast.Warning("Vui lòng chọn nhân sự và loại khen thưởng.", "05.2 Khen thưởng"); return; }
            // Sửa: Lấy ngày khen thưởng từ DatePicker thay vì phân tích chuỗi.
            if (!NewRewardDate.HasValue) { _toast.Error("Vui lòng chọn ngày khen thưởng.", "05.2 Khen thưởng"); return; }
            DateTime rDate = NewRewardDate.Value.Date;
            decimal bonus = decimal.TryParse(NewRewardBonusText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal b) ? b : 0m;
            decimal kpi = decimal.TryParse(NewRewardKpiText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal k) ? k : 0m;
            try
            {
                await _apiClient.CreateRewardAsync(new En_EmployeeReward
                {
                    IdEmployee = NewRewardEmployee.IdEmployee,
                    IdRewardType = NewRewardType.Id,
                    RewardDate = rDate,
                    BonusAmount = bonus,
                    KpiBonusPoints = kpi,
                    Reason = NewRewardReason?.Trim(),
                    ApprovalStatus = "Pending"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo quyết định khen thưởng.", "05.2 Khen thưởng");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.2 Khen thưởng"); }
        }

        private async Task ApproveAsync(int id, bool approve)
        {
            try
            {
                await _apiClient.ApproveRewardAsync(id, approve);
                _toast.Success(approve ? "Đã phê duyệt khen thưởng." : "Đã từ chối khen thưởng.", "05.2 Khen thưởng");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.2 Khen thưởng"); }
        }

        private void OpenCreateTypeDialog()
        {
            NewTypeCode = $"RW_{DateTime.Now:HHmm}";
            NewTypeName = string.Empty;
            NewTypeBonusText = "1000000";
            NewTypeKpiText = "1.0";
            _dialog.ShowDialog(this, "RewardTypeCreateDialogTemplate", 520, 440);
        }

        private async Task CreateTypeAsync()
        {
            if (string.IsNullOrWhiteSpace(NewTypeCode) || string.IsNullOrWhiteSpace(NewTypeName)) { _toast.Warning("Nhập mã và tên loại khen thưởng.", "05.2 Khen thưởng"); return; }
            decimal bonus = decimal.TryParse(NewTypeBonusText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal b) ? b : 0m;
            decimal kpi = decimal.TryParse(NewTypeKpiText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal k) ? k : 0m;
            try
            {
                await _apiClient.CreateRewardTypeAsync(new En_RewardType
                {
                    Id = NewTypeCode.Trim().ToUpperInvariant(),
                    Code = NewTypeCode.Trim().ToUpperInvariant(),
                    DisplayName = NewTypeName.Trim(),
                    DefaultBonusAmount = bonus,
                    DefaultKpiBonusPoints = kpi
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã thêm loại khen thưởng mới.", "05.2 Khen thưởng");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.2 Khen thưởng"); }
        }
    }
}
