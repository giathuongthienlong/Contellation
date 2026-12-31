// Thêm mới: ViewModel màn hình 04.3 Đánh giá KPI kết nối /api/hrm/kpi và /api/hrm/kpi/calculate (đa công ty).
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interfaces.Control;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    /// <summary>ViewModel điều phối màn hình 04.3 Đánh giá KPI.</summary>
    public sealed class KpiEvaluationViewModel : OnChanged, In_KpiEvaluationViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _canApprove = true;
        private En_PayrollPeriod? _selectedPeriod;
        private En_EmployeeKpiDetail? _selectedKpi;

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public ObservableCollection<En_PayrollPeriod> Periods { get; } = new();
        public En_PayrollPeriod? SelectedPeriod
        {
            get => _selectedPeriod;
            set { if (SetProperty(ref _selectedPeriod, value) && value is not null) _ = LoadKpiAsync(value.PeriodId); }
        }

        public ObservableCollection<En_EmployeeKpiDetail> KpiRows { get; } = new();
        public En_EmployeeKpiDetail? SelectedKpi { get => _selectedKpi; set => SetProperty(ref _selectedKpi, value); }

        public decimal AverageScore10 => KpiRows.Count == 0 ? 0m : Math.Round(KpiRows.Average(x => x.KpiScore10), 2);
        public int GradeACount => KpiRows.Count(x => string.Equals(x.KpiGrade, "A", StringComparison.OrdinalIgnoreCase));
        public decimal TotalKpiBonus => KpiRows.Sum(x => x.KpiBonusAmount);
        public int TotalEvaluated => KpiRows.Count;

        public ICommand RefreshCommand { get; }
        public ICommand CalculateKpiCommand { get; }
        public ICommand OpenDetailDialogCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public KpiEvaluationViewModel(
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
            CalculateKpiCommand = new RelayCommand<object>(async _ => await CalculateKpiAsync());
            OpenDetailDialogCommand = new RelayCommand<object>(p => { if (p is En_EmployeeKpiDetail k) { SelectedKpi = k; _dialog.ShowDialog(this, "KpiDetailDialogTemplate", 620, 520); } });
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            CanApprove = menuItem?.CanApprove ?? true;
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            OnPropertyChanged(nameof(ActiveCompanyId));
            try
            {
                string? keepId = SelectedPeriod?.PeriodId;
                List<En_PayrollPeriod> periods = await _apiClient.GetPayrollPeriodsAsync(ct);
                Periods.Clear();
                foreach (En_PayrollPeriod p in periods) Periods.Add(p);

                En_PayrollPeriod? pick = Periods.FirstOrDefault(p => p.PeriodId == keepId) ?? Periods.FirstOrDefault();
                _selectedPeriod = pick;
                OnPropertyChanged(nameof(SelectedPeriod));
                if (pick is not null)
                    await LoadKpiAsync(pick.PeriodId, ct);
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.3 Đánh giá KPI");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadKpiAsync(string periodId, CancellationToken ct = default)
        {
            try
            {
                List<En_EmployeeKpiDetail> rows = await _apiClient.GetKpiDetailsAsync(periodId, ct);
                KpiRows.Clear();
                foreach (En_EmployeeKpiDetail r in rows) KpiRows.Add(r);
                RaiseSummary();
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.3 Đánh giá KPI");
            }
        }

        private async Task CalculateKpiAsync()
        {
            if (SelectedPeriod is null) { _toast.Warning("Chưa chọn kỳ KPI.", "04.3 Đánh giá KPI"); return; }
            try
            {
                List<En_EmployeeKpiDetail> rows = await _apiClient.CalculateKpiAsync(new En_CalculateKpiRequest
                {
                    PeriodId = SelectedPeriod.PeriodId,
                    IdEmployee = null
                });
                KpiRows.Clear();
                foreach (En_EmployeeKpiDetail r in rows) KpiRows.Add(r);
                RaiseSummary();
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                _toast.Success($"Đã tổng hợp KPI kỳ {SelectedPeriod.PeriodId} từ Bảng theo dõi công việc.", "04.3 Đánh giá KPI");
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.3 Đánh giá KPI");
            }
        }

        private void RaiseSummary()
        {
            OnPropertyChanged(nameof(AverageScore10));
            OnPropertyChanged(nameof(GradeACount));
            OnPropertyChanged(nameof(TotalKpiBonus));
            OnPropertyChanged(nameof(TotalEvaluated));
        }
    }
}
