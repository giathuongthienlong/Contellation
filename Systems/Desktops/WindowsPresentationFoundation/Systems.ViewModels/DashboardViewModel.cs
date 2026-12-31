// Thêm mới: ViewModel vùng nội dung 01.2 Tổng quan Quản trị Nhân sự, nạp dữ liệu thực từ Contellation.API qua HrmDashboardAggregator.
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using System.Collections.ObjectModel;
using Systems.Interfaces;
using Systems.ViewModels.Services;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel cho màn hình 01.2 Dashboard (4 thẻ KPI, phân bổ đa công ty, phê duyệt nhanh, tóm tắt kỳ lương & KPI).
    /// </summary>
    public sealed class DashboardViewModel : OnChanged, In_DashboardViewModel
    {
        private readonly HrmDashboardAggregator _aggregator;
        // Thêm mới: Dịch vụ Toast thay thế các InfoBar trên màn hình Dashboard 01.2.
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private string _periodLabel = $"Tháng {DateTime.Today:MM/yyyy}";
        private bool _hasQuickAlert;
        private string _quickAlertMessage = string.Empty;
        private bool _hasError;
        private string _errorMessage = string.Empty;
        private bool _hasActionNotice;
        private string _actionNoticeMessage = string.Empty;

        private string _totalEmployeesTitle = "TỔNG NHÂN SỰ";
        private string _totalEmployeesValue = "0";
        private string _totalEmployeesSubtext = "Đang tải dữ liệu...";
        private string _todayAttendanceValue = "0 / 0";
        private string _todayAttendanceSubtext = "0% đi làm · 0 đi muộn · 0 phép";
        private string _activeTasksValue = "0";
        private string _activeTasksSubtext = "0 chờ kiểm thử · TB 0★";
        private string _monthlyViolationsValue = "0 vụ";
        private string _monthlyViolationsSubtext = "0 chờ duyệt · 0 đã xử lý";

        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }
        public string PeriodLabel { get => _periodLabel; set => SetProperty(ref _periodLabel, value); }
        public bool HasQuickAlert { get => _hasQuickAlert; set => SetProperty(ref _hasQuickAlert, value); }
        public string QuickAlertMessage { get => _quickAlertMessage; set => SetProperty(ref _quickAlertMessage, value); }
        public bool HasError { get => _hasError; set => SetProperty(ref _hasError, value); }
        public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }
        public bool HasActionNotice { get => _hasActionNotice; set => SetProperty(ref _hasActionNotice, value); }
        public string ActionNoticeMessage { get => _actionNoticeMessage; set => SetProperty(ref _actionNoticeMessage, value); }

        public string TotalEmployeesTitle { get => _totalEmployeesTitle; set => SetProperty(ref _totalEmployeesTitle, value); }
        public string TotalEmployeesValue { get => _totalEmployeesValue; set => SetProperty(ref _totalEmployeesValue, value); }
        public string TotalEmployeesSubtext { get => _totalEmployeesSubtext; set => SetProperty(ref _totalEmployeesSubtext, value); }

        public string TodayAttendanceValue { get => _todayAttendanceValue; set => SetProperty(ref _todayAttendanceValue, value); }
        public string TodayAttendanceSubtext { get => _todayAttendanceSubtext; set => SetProperty(ref _todayAttendanceSubtext, value); }

        public string ActiveTasksValue { get => _activeTasksValue; set => SetProperty(ref _activeTasksValue, value); }
        public string ActiveTasksSubtext { get => _activeTasksSubtext; set => SetProperty(ref _activeTasksSubtext, value); }

        public string MonthlyViolationsValue { get => _monthlyViolationsValue; set => SetProperty(ref _monthlyViolationsValue, value); }
        public string MonthlyViolationsSubtext { get => _monthlyViolationsSubtext; set => SetProperty(ref _monthlyViolationsSubtext, value); }

        public ObservableCollection<In_DashboardCompanyStat> CompanyStats { get; } = new();
        public ObservableCollection<In_DashboardApprovalItem> QuickApprovals { get; } = new();
        public ObservableCollection<In_DashboardPayrollRow> PayrollRows { get; } = new();

        public IRelayCommand RefreshCommand { get; }
        public IRelayCommand ExportReportCommand { get; }
        public IRelayCommand AddEmployeeCommand { get; }

        public DashboardViewModel(HrmDashboardAggregator aggregator, In_ToastService? toastService = null)
        {
            _aggregator = aggregator;
            _toast = toastService ?? ToastService.Default;

            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            ExportReportCommand = new RelayCommand<object>(_ =>
            {
                ActionNoticeMessage = "Tính năng xuất báo cáo tổng quan HRM sẽ được mở ở bước tiếp theo sau khi kiểm thử kết nối API.";
                HasActionNotice = true;
                // Thay đổi: Hiển thị thông báo bằng Toast thay vì InfoBar inline.
                _toast.Info(ActionNoticeMessage, "Xuất báo cáo");
            });
            AddEmployeeCommand = new RelayCommand<object>(_ =>
            {
                ActionNoticeMessage = "Biểu mẫu thêm nhân sự mới (màn hình 02.1) đang sẵn sàng ghép tiếp vào nhánh này.";
                HasActionNotice = true;
            });
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            if (IsLoading) return;
            IsLoading = true;
            HasError = false;
            ErrorMessage = string.Empty;

            try
            {
                In_DashboardSummary summary = await _aggregator.LoadSummaryAsync(ct);
                ApplySummary(summary);
            }
            catch (HrmApiException ex)
            {
                ErrorMessage = ex.Message;
                HasError = true;
                _toast.Error(ErrorMessage, "Lỗi tải dữ liệu");
            }
            catch (Exception ex)
            {
                // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                ErrorMessage = $"Không thể tải dữ liệu trang tổng quan: {ex.Message}";
                HasError = true;
                _toast.Error(ErrorMessage, "Lỗi tải dữ liệu");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ApplySummary(In_DashboardSummary summary)
        {
            PeriodLabel = summary.PeriodLabel;
            HasQuickAlert = summary.HasQuickAlert;
            QuickAlertMessage = summary.QuickAlertMessage;

            TotalEmployeesTitle = summary.TotalEmployeesTitle;
            TotalEmployeesValue = summary.TotalEmployeesValue;
            TotalEmployeesSubtext = summary.TotalEmployeesSubtext;

            TodayAttendanceValue = summary.TodayAttendanceValue;
            TodayAttendanceSubtext = summary.TodayAttendanceSubtext;

            ActiveTasksValue = summary.ActiveTasksValue;
            ActiveTasksSubtext = summary.ActiveTasksSubtext;

            MonthlyViolationsValue = summary.MonthlyViolationsValue;
            MonthlyViolationsSubtext = summary.MonthlyViolationsSubtext;

            CompanyStats.Clear();
            foreach (In_DashboardCompanyStat item in summary.CompanyStats)
                CompanyStats.Add(item);

            QuickApprovals.Clear();
            foreach (In_DashboardApprovalItem item in summary.QuickApprovals)
                QuickApprovals.Add(item);

            PayrollRows.Clear();
            foreach (In_DashboardPayrollRow item in summary.PayrollRows)
                PayrollRows.Add(item);

            if (!string.IsNullOrWhiteSpace(summary.WarningOrErrorMessage))
            {
                ErrorMessage = summary.WarningOrErrorMessage;
                HasError = true;
                // Thay đổi: Hiện lỗi tải một phần nguồn dữ liệu Dashboard bằng Toast.
                _toast.Error(ErrorMessage, "Lỗi tải dữ liệu");
            }
            else if (summary.HasQuickAlert && !string.IsNullOrWhiteSpace(summary.QuickAlertMessage))
            {
                // Thay đổi: Hiện cảnh báo nhanh (giấy tờ quá hạn / vi phạm chờ duyệt / hợp đồng sắp hết hạn) bằng Toast cảnh báo.
                _toast.Warning(summary.QuickAlertMessage, "Cảnh báo nhanh");
            }
        }
    }
}
