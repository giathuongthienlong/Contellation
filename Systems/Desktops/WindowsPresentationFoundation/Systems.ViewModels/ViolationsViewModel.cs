// Thêm mới: ViewModel màn hình 05.1 Vi phạm & Kỷ luật kết nối đầy đủ API Violations + ViolationAppeals + Evidences.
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
    /// <summary>ViewModel điều phối màn hình 05.1 Vi phạm &amp; Kỷ luật.</summary>
    public sealed class ViolationsViewModel : OnChanged, In_ViolationsViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_HrmDialogService _dialog;
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _canCreate = true;
        private bool _canDelete = true;
        private bool _canApprove = true;

        private En_EmployeeProfile? _newViolationEmployee;
        private En_ViolationType? _newViolationType;
        // Sửa: Đổi NewViolationDateText từ chuỗi sang DateTime? để liên kết trực tiếp với DatePicker.
        private DateTime? _newViolationDate = DateTime.Today;
        private string _newViolationPenaltyText = "200000";
        private string _newViolationKpiText = "0.5";
        private string _newViolationDesc = string.Empty;

        private En_EmployeeViolation? _selectedViolation;
        private string _newEvidenceFileName = string.Empty;
        private string _newEvidenceFileUrl = string.Empty;
        private string _newEvidenceDesc = string.Empty;

        private En_EmployeeViolationAppeal? _selectedAppeal;
        private string _newAppealReason = string.Empty;
        private string _resolveDecision = "Upheld";
        private string _resolveNote = string.Empty;
        private string _resolvePenaltyText = "0";

        private string _newTypeCode = string.Empty;
        private string _newTypeName = string.Empty;
        private string _newTypeSeverityText = "2";
        private string _newTypePenaltyText = "200000";
        private string _newTypeKpiText = "0.5";

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool CanCreate { get => _canCreate; private set => SetProperty(ref _canCreate, value); }
        public bool CanDelete { get => _canDelete; private set => SetProperty(ref _canDelete, value); }
        public bool CanApprove { get => _canApprove; private set => SetProperty(ref _canApprove, value); }
        public string ActiveCompanyId => _session.ActiveCompanyId ?? string.Empty;

        public int TotalViolations => Violations.Count;
        public int PendingViolations => Violations.Count(v => string.Equals(v.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase));
        public int OpenAppeals => Appeals.Count(a => string.Equals(a.Status, "Submitted", StringComparison.OrdinalIgnoreCase) || string.Equals(a.Status, "UnderReview", StringComparison.OrdinalIgnoreCase));
        public decimal TotalPenaltyAmount => Violations.Sum(v => v.PenaltyAmount);

        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public ObservableCollection<En_ViolationType> ViolationTypes { get; } = new();
        public ObservableCollection<En_EmployeeViolation> Violations { get; } = new();
        public ObservableCollection<En_EmployeeViolationAppeal> Appeals { get; } = new();
        public ObservableCollection<En_EmployeeViolationEvidence> SelectedEvidences { get; } = new();
        public ObservableCollection<string> ResolveDecisionOptions { get; } = new() { "Upheld", "Reduced", "Overturned", "Rejected" };

        public En_EmployeeProfile? NewViolationEmployee { get => _newViolationEmployee; set => SetProperty(ref _newViolationEmployee, value); }
        public En_ViolationType? NewViolationType
        {
            get => _newViolationType;
            set
            {
                if (SetProperty(ref _newViolationType, value) && value is not null)
                {
                    NewViolationPenaltyText = value.DefaultPenaltyAmount.ToString("0", CultureInfo.InvariantCulture);
                    NewViolationKpiText = value.DefaultKpiPenaltyPoints.ToString("0.##", CultureInfo.InvariantCulture);
                }
            }
        }
        /// <summary>Giá trị ngày được chọn trên DatePicker; null khi chưa chọn.</summary>
        // Sửa: Thay NewViolationDateText bằng NewViolationDate kiểu DateTime? bỏ bước nhập ngày dạng chuỗi.
        public DateTime? NewViolationDate { get => _newViolationDate; set => SetProperty(ref _newViolationDate, value); }
        public string NewViolationPenaltyText { get => _newViolationPenaltyText; set => SetProperty(ref _newViolationPenaltyText, value); }
        public string NewViolationKpiText { get => _newViolationKpiText; set => SetProperty(ref _newViolationKpiText, value); }
        public string NewViolationDesc { get => _newViolationDesc; set => SetProperty(ref _newViolationDesc, value); }

        public En_EmployeeViolation? SelectedViolation
        {
            get => _selectedViolation;
            set { if (SetProperty(ref _selectedViolation, value)) OnPropertyChanged(nameof(IsSelectedViolationWritable)); }
        }
        public bool IsSelectedViolationWritable => SelectedViolation is not null
            && (string.IsNullOrWhiteSpace(SelectedViolation.CompanyId)
                || string.Equals(SelectedViolation.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase));

        public string NewEvidenceFileName { get => _newEvidenceFileName; set => SetProperty(ref _newEvidenceFileName, value); }
        public string NewEvidenceFileUrl { get => _newEvidenceFileUrl; set => SetProperty(ref _newEvidenceFileUrl, value); }
        public string NewEvidenceDesc { get => _newEvidenceDesc; set => SetProperty(ref _newEvidenceDesc, value); }

        public En_EmployeeViolationAppeal? SelectedAppeal { get => _selectedAppeal; set => SetProperty(ref _selectedAppeal, value); }
        public string NewAppealReason { get => _newAppealReason; set => SetProperty(ref _newAppealReason, value); }
        public string ResolveDecision { get => _resolveDecision; set => SetProperty(ref _resolveDecision, value); }
        public string ResolveNote { get => _resolveNote; set => SetProperty(ref _resolveNote, value); }
        public string ResolvePenaltyText { get => _resolvePenaltyText; set => SetProperty(ref _resolvePenaltyText, value); }

        public string NewTypeCode { get => _newTypeCode; set => SetProperty(ref _newTypeCode, value); }
        public string NewTypeName { get => _newTypeName; set => SetProperty(ref _newTypeName, value); }
        public string NewTypeSeverityText { get => _newTypeSeverityText; set => SetProperty(ref _newTypeSeverityText, value); }
        public string NewTypePenaltyText { get => _newTypePenaltyText; set => SetProperty(ref _newTypePenaltyText, value); }
        public string NewTypeKpiText { get => _newTypeKpiText; set => SetProperty(ref _newTypeKpiText, value); }

        public ICommand RefreshCommand { get; }
        public ICommand OpenCreateViolationDialogCommand { get; }
        public ICommand CreateViolationCommand { get; }
        public ICommand ApproveViolationCommand { get; }
        public ICommand RejectViolationCommand { get; }
        public ICommand DeleteViolationCommand { get; }
        public ICommand OpenEvidenceDialogCommand { get; }
        public ICommand AddEvidenceCommand { get; }
        public ICommand OpenAppealDialogCommand { get; }
        public ICommand SubmitAppealCommand { get; }
        public ICommand StartAppealReviewCommand { get; }
        public ICommand OpenResolveAppealDialogCommand { get; }
        public ICommand ResolveAppealCommand { get; }
        public ICommand OpenCreateTypeDialogCommand { get; }
        public ICommand CreateTypeCommand { get; }
        public ICommand CloseDialogCommand { get; }

        public ViolationsViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_HrmDialogService dialog, In_ToastService toast)
        {
            _apiClient = apiClient;
            _session = session;
            _dialog = dialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(async _ => await LoadAsync());
            OpenCreateViolationDialogCommand = new RelayCommand<object>(_ => OpenCreateViolationDialog());
            CreateViolationCommand = new RelayCommand<object>(async _ => await CreateViolationAsync());
            ApproveViolationCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeViolation v) await ApproveAsync(v.Id, true); });
            RejectViolationCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeViolation v) await ApproveAsync(v.Id, false); });
            DeleteViolationCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeViolation v) await DeleteAsync(v.Id); });
            OpenEvidenceDialogCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeViolation v) await OpenEvidenceDialogAsync(v); });
            AddEvidenceCommand = new RelayCommand<object>(async _ => await AddEvidenceAsync());
            OpenAppealDialogCommand = new RelayCommand<object>(p => { if (p is En_EmployeeViolation v) { SelectedViolation = v; NewAppealReason = string.Empty; _dialog.ShowDialog(this, "ViolationAppealCreateDialogTemplate", 560, 420); } });
            SubmitAppealCommand = new RelayCommand<object>(async _ => await SubmitAppealAsync());
            StartAppealReviewCommand = new RelayCommand<object>(async p => { if (p is En_EmployeeViolationAppeal a) await StartReviewAsync(a.Id); });
            OpenResolveAppealDialogCommand = new RelayCommand<object>(p => { if (p is En_EmployeeViolationAppeal a) { SelectedAppeal = a; ResolveDecision = "Reduced"; ResolveNote = string.Empty; ResolvePenaltyText = "0"; _dialog.ShowDialog(this, "ViolationAppealResolveDialogTemplate", 560, 460); } });
            ResolveAppealCommand = new RelayCommand<object>(async _ => await ResolveAppealAsync());
            OpenCreateTypeDialogCommand = new RelayCommand<object>(_ => OpenCreateTypeDialog());
            CreateTypeCommand = new RelayCommand<object>(async _ => await CreateTypeAsync());
            CloseDialogCommand = new RelayCommand<object>(_ => _dialog.CloseActiveDialog());
        }

        public void ApplyPermissions(In_SidebarNavItem? menuItem)
        {
            CanCreate = menuItem?.CanCreate ?? true;
            CanDelete = menuItem?.CanDelete ?? true;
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
                var typT = _apiClient.GetViolationTypesAsync(ct);
                var vioT = _apiClient.GetViolationsAsync(100, ct);
                var appT = _apiClient.GetViolationAppealsAsync(null, null, ct);
                await Task.WhenAll(empT, typT, vioT, appT);

                Employees.Clear(); foreach (var e in empT.Result) Employees.Add(e);
                ViolationTypes.Clear(); foreach (var t in typT.Result) ViolationTypes.Add(t);
                Violations.Clear(); foreach (var v in vioT.Result) Violations.Add(v);
                Appeals.Clear(); foreach (var a in appT.Result) Appeals.Add(a);
                RaiseSummary();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
            finally { IsLoading = false; }
        }

        private void OpenCreateViolationDialog()
        {
            NewViolationEmployee = Employees.FirstOrDefault(e => string.Equals(e.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? Employees.FirstOrDefault();
            NewViolationType = ViolationTypes.FirstOrDefault(t => string.Equals(t.CompanyId, ActiveCompanyId, StringComparison.OrdinalIgnoreCase)) ?? ViolationTypes.FirstOrDefault();
            // Sửa: Đặt lại NewViolationDate bằng DateTime thay cho chuỗi.
            NewViolationDate = DateTime.Today;
            NewViolationDesc = string.Empty;
            _dialog.ShowDialog(this, "ViolationCreateDialogTemplate", 620, 560);
        }

        private async Task CreateViolationAsync()
        {
            if (NewViolationEmployee is null || NewViolationType is null) { _toast.Warning("Vui lòng chọn nhân sự và loại vi phạm.", "05.1 Vi phạm & Kỷ luật"); return; }
            // Sửa: Lấy ngày vi phạm từ DatePicker thay vì phân tích chuỗi.
            if (!NewViolationDate.HasValue) { _toast.Error("Vui lòng chọn ngày vi phạm.", "05.1 Vi phạm & Kỷ luật"); return; }
            DateTime vDate = NewViolationDate.Value.Date;
            decimal pen = decimal.TryParse(NewViolationPenaltyText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal p) ? p : 0m;
            decimal kpi = decimal.TryParse(NewViolationKpiText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal k) ? k : 0m;
            try
            {
                await _apiClient.CreateViolationAsync(new En_EmployeeViolation
                {
                    IdEmployee = NewViolationEmployee.IdEmployee,
                    IdViolationType = NewViolationType.Id,
                    ViolationDate = vDate,
                    Description = NewViolationDesc?.Trim(),
                    PenaltyAmount = pen,
                    KpiPenaltyPoints = kpi,
                    ApprovalStatus = "Pending"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã lập biên bản vi phạm.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task ApproveAsync(int id, bool approve)
        {
            try
            {
                await _apiClient.ApproveViolationAsync(id, approve);
                _toast.Success(approve ? "Đã duyệt biên bản vi phạm." : "Đã từ chối biên bản vi phạm.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task DeleteAsync(int id)
        {
            try
            {
                await _apiClient.DeleteViolationAsync(id);
                _toast.Success("Đã xóa biên bản vi phạm.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task OpenEvidenceDialogAsync(En_EmployeeViolation violation)
        {
            SelectedViolation = violation;
            NewEvidenceFileName = string.Empty;
            NewEvidenceFileUrl = string.Empty;
            NewEvidenceDesc = string.Empty;
            SelectedEvidences.Clear();
            _dialog.ShowDialog(this, "ViolationEvidenceDialogTemplate", 680, 620);
            try
            {
                var list = await _apiClient.GetViolationEvidencesAsync(violation.Id);
                foreach (var ev in list) SelectedEvidences.Add(ev);
            }
            catch (Exception ex) { _toast.Warning(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task AddEvidenceAsync()
        {
            if (SelectedViolation is null || string.IsNullOrWhiteSpace(NewEvidenceFileName) || string.IsNullOrWhiteSpace(NewEvidenceFileUrl))
            {
                _toast.Warning("Vui lòng nhập tên tệp và đường dẫn chứng cứ.", "05.1 Vi phạm & Kỷ luật");
                return;
            }
            try
            {
                await _apiClient.AddViolationEvidenceAsync(SelectedViolation.Id, new En_EmployeeViolationEvidence
                {
                    ViolationId = SelectedViolation.Id,
                    FileName = NewEvidenceFileName.Trim(),
                    FileUrl = NewEvidenceFileUrl.Trim(),
                    FileType = "Document",
                    Description = NewEvidenceDesc?.Trim()
                });
                NewEvidenceFileName = string.Empty;
                NewEvidenceFileUrl = string.Empty;
                NewEvidenceDesc = string.Empty;
                var list = await _apiClient.GetViolationEvidencesAsync(SelectedViolation.Id);
                SelectedEvidences.Clear();
                foreach (var ev in list) SelectedEvidences.Add(ev);
                _toast.Success("Đã đính kèm chứng cứ vi phạm.", "05.1 Vi phạm & Kỷ luật");
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task SubmitAppealAsync()
        {
            if (SelectedViolation is null || string.IsNullOrWhiteSpace(NewAppealReason))
            {
                _toast.Warning("Vui lòng nhập lý do khiếu nại.", "05.1 Vi phạm & Kỷ luật");
                return;
            }
            try
            {
                await _apiClient.SubmitViolationAppealAsync(new En_EmployeeViolationAppeal
                {
                    ViolationId = SelectedViolation.Id,
                    IdEmployee = SelectedViolation.IdEmployee,
                    AppealReason = NewAppealReason.Trim(),
                    Status = "Submitted"
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã gửi đơn khiếu nại vi phạm.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task StartReviewAsync(int appealId)
        {
            try
            {
                await _apiClient.StartViolationAppealReviewAsync(appealId);
                _toast.Success("Đã chuyển khiếu nại sang trạng thái đang xem xét.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private async Task ResolveAppealAsync()
        {
            if (SelectedAppeal is null) return;
            decimal? adjPen = decimal.TryParse(ResolvePenaltyText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal p) ? p : null;
            try
            {
                await _apiClient.ResolveViolationAppealAsync(SelectedAppeal.Id, new En_ResolveAppealRequest
                {
                    Approve = !string.Equals(ResolveDecision, "Rejected", StringComparison.OrdinalIgnoreCase),
                    ResolutionNote = string.IsNullOrWhiteSpace(ResolveNote) ? "Đã giải quyết khiếu nại." : ResolveNote.Trim(),
                    AdjustedPenaltyAmount = adjPen
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã giải quyết đơn khiếu nại.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private void OpenCreateTypeDialog()
        {
            NewTypeCode = $"VT_{DateTime.Now:HHmm}";
            NewTypeName = string.Empty;
            NewTypeSeverityText = "2";
            NewTypePenaltyText = "200000";
            NewTypeKpiText = "0.5";
            _dialog.ShowDialog(this, "ViolationTypeCreateDialogTemplate", 560, 480);
        }

        private async Task CreateTypeAsync()
        {
            if (string.IsNullOrWhiteSpace(NewTypeCode) || string.IsNullOrWhiteSpace(NewTypeName))
            {
                _toast.Warning("Vui lòng nhập mã và tên loại vi phạm.", "05.1 Vi phạm & Kỷ luật");
                return;
            }
            int sev = int.TryParse(NewTypeSeverityText, out int s) ? Math.Clamp(s, 1, 5) : 2;
            decimal pen = decimal.TryParse(NewTypePenaltyText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal p) ? p : 0m;
            decimal kpi = decimal.TryParse(NewTypeKpiText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal k) ? k : 0m;
            try
            {
                await _apiClient.CreateViolationTypeAsync(new En_ViolationType
                {
                    Id = NewTypeCode.Trim().ToUpperInvariant(),
                    Code = NewTypeCode.Trim().ToUpperInvariant(),
                    DisplayName = NewTypeName.Trim(),
                    SeverityLevel = sev,
                    DefaultPenaltyAmount = pen,
                    DefaultKpiPenaltyPoints = kpi
                });
                _dialog.CloseActiveDialog();
                _toast.Success("Đã tạo loại vi phạm mới.", "05.1 Vi phạm & Kỷ luật");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message, "05.1 Vi phạm & Kỷ luật"); }
        }

        private void RaiseSummary()
        {
            OnPropertyChanged(nameof(TotalViolations));
            OnPropertyChanged(nameof(PendingViolations));
            OnPropertyChanged(nameof(OpenAppeals));
            OnPropertyChanged(nameof(TotalPenaltyAmount));
        }
    }
}
