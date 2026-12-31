// Thêm mới: ViewModel màn hình 04.2 Tính lương chuẩn VN kết nối /api/hrm/periods và /api/hrm/payroll (tính lương, phiếu lương chi tiết, đa công ty).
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
    /// <summary>ViewModel điều phối màn hình 04.2 Tính lương chuẩn VN.</summary>
    public sealed class PayrollVnViewModel : OnChanged, In_PayrollVnViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _canCreate = true;
        private bool _canApprove = true;
        private En_PayrollPeriod? _selectedPeriod;
        private En_PayrollSummary? _selectedPayslip;

        private string _newPeriodId = $"PP{DateTime.Today.Year}{DateTime.Today.Month:D2}";
        private string _newYearText = DateTime.Today.Year.ToString();
        private string _newMonthText = DateTime.Today.Month.ToString();
        private string _newStandardDaysText = "22";

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public ObservableCollection<En_PayrollPeriod> Periods { get; } = new();
        public En_PayrollPeriod? SelectedPeriod
        {
            get => _selectedPeriod;
            set { if (SetProperty(ref _selectedPeriod, value) && value is not null) _ = LoadSummariesAsync(value.PeriodId); }
        }

        public ObservableCollection<En_PayrollSummary> Summaries { get; } = new();
        public En_PayrollSummary? SelectedPayslip { get => _selectedPayslip; set => SetProperty(ref _selectedPayslip, value); }

        public decimal TotalGross => Summaries.Sum(x => x.GrossSalary);
        public decimal TotalInsurance => Summaries.Sum(x => x.SocialInsurance + x.HealthInsurance + x.UnemploymentInsurance);
        public decimal TotalPit => Summaries.Sum(x => x.PIT);
        public decimal TotalNet => Summaries.Sum(x => x.NetSalary);

        public string NewPeriodId { get => _newPeriodId; set => SetProperty(ref _newPeriodId, value); }
        public string NewYearText { get => _newYearText; set => SetProperty(ref _newYearText, value); }
        public string NewMonthText { get => _newMonthText; set => SetProperty(ref _newMonthText, value); }
        public string NewStandardDaysText { get => _newStandardDaysText; set => SetProperty(ref _newStandardDaysText, value); }

        public ICommand RefreshCommand { get; }
        public ICommand CalculatePayrollCommand { get; }
        public ICommand OpenCreatePeriodDialogCommand { get; }
        public ICommand CreatePeriodCommand { get; }
        public ICommand OpenPayslipDialogCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public PayrollVnViewModel(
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
            CalculatePayrollCommand = new RelayCommand<object>(async _ => await CalculatePayrollAsync());
            OpenCreatePeriodDialogCommand = new RelayCommand<object>(_ => OpenCreatePeriodDialog());
            CreatePeriodCommand = new RelayCommand<object>(async _ => await CreatePeriodAsync());
            OpenPayslipDialogCommand = new RelayCommand<object>(p => { if (p is En_PayrollSummary s) { SelectedPayslip = s; _dialog.ShowDialog(this, "PayrollPayslipDialogTemplate", 740, 720); } });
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
                string? keepId = SelectedPeriod?.PeriodId;
                List<En_PayrollPeriod> periods = await _apiClient.GetPayrollPeriodsAsync(ct);
                Periods.Clear();
                foreach (En_PayrollPeriod p in periods) Periods.Add(p);

                En_PayrollPeriod? pick = Periods.FirstOrDefault(p => p.PeriodId == keepId) ?? Periods.FirstOrDefault();
                _selectedPeriod = pick;
                OnPropertyChanged(nameof(SelectedPeriod));
                if (pick is not null)
                    await LoadSummariesAsync(pick.PeriodId, ct);
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.2 Tính lương chuẩn VN");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadSummariesAsync(string periodId, CancellationToken ct = default)
        {
            try
            {
                List<En_PayrollSummary> list = await _apiClient.GetPayrollSummariesAsync(periodId, ct);
                Summaries.Clear();
                foreach (En_PayrollSummary row in list) Summaries.Add(row);
                RaiseTotals();
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.2 Tính lương chuẩn VN");
            }
        }

        private async Task CalculatePayrollAsync()
        {
            if (SelectedPeriod is null) { _toast.Warning("Chưa chọn kỳ lương.", "04.2 Tính lương chuẩn VN"); return; }
            try
            {
                List<En_PayrollSummary> list = await _apiClient.CalculatePayrollAsync(new En_CalculateKpiRequest
                {
                    PeriodId = SelectedPeriod.PeriodId,
                    IdEmployee = null
                });
                Summaries.Clear();
                foreach (En_PayrollSummary row in list) Summaries.Add(row);
                RaiseTotals();
                _toast.Success($"Đã tính bảng lương kỳ {SelectedPeriod.PeriodId} cho công ty {ActiveCompanyId}.", "04.2 Tính lương chuẩn VN");
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.2 Tính lương chuẩn VN");
            }
        }

        private void OpenCreatePeriodDialog()
        {
            if (!CanCreate) { _toast.Warning("Bạn không có quyền tạo kỳ lương.", "04.2 Tính lương chuẩn VN"); return; }
            DateTime next = DateTime.Today.AddMonths(1);
            NewPeriodId = $"PP{next.Year}{next.Month:D2}";
            NewYearText = next.Year.ToString();
            NewMonthText = next.Month.ToString();
            NewStandardDaysText = "22";
            _dialog.ShowDialog(this, "PayrollPeriodCreateDialogTemplate", 520, 460);
        }

        private async Task CreatePeriodAsync()
        {
            if (!short.TryParse(NewYearText, out short yr) || !byte.TryParse(NewMonthText, out byte mo) || mo < 1 || mo > 12)
            {
                _toast.Warning("Năm hoặc tháng kỳ lương không hợp lệ.", "04.2 Tính lương chuẩn VN");
                return;
            }
            decimal stdDays = decimal.TryParse(NewStandardDaysText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal d) ? d : 22m;
            DateTime from = new(yr, mo, 1);
            DateTime to = from.AddMonths(1).AddDays(-1);
            try
            {
                await _apiClient.CreatePayrollPeriodAsync(new En_PayrollPeriod
                {
                    PeriodId = string.IsNullOrWhiteSpace(NewPeriodId) ? $"PP{yr}{mo:D2}" : NewPeriodId.Trim(),
                    YearNum = yr,
                    MonthNum = mo,
                    FromDate = from,
                    ToDate = to,
                    StandardWorkDays = stdDays,
                    Status = "Open"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo kỳ lương mới.", "04.2 Tính lương chuẩn VN");
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast.Error(ex.Message, "04.2 Tính lương chuẩn VN");
            }
        }

        private void RaiseTotals()
        {
            OnPropertyChanged(nameof(TotalGross));
            OnPropertyChanged(nameof(TotalInsurance));
            OnPropertyChanged(nameof(TotalPit));
            OnPropertyChanged(nameof(TotalNet));
        }
    }
}
