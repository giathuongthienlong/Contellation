// Thêm mới: ViewModel màn hình 02.4 Sơ đồ tổ chức & Cây đa công ty (A -> AB, AC, phòng ban và chức vụ).
using Contellation.Custom.Controls;
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.Authentication;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Systems.Interfaces;
using Systems.ViewModels.Models;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel điều phối màn hình 02.4 Sơ đồ tổ chức và cây đa công ty.
    /// </summary>
    public sealed class OrgChartViewModel : OnChanged, In_OrgChartViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        // Thêm mới: Dịch vụ Toast báo lỗi trên màn hình 02.4 Sơ đồ tổ chức.
        private readonly In_ToastService _toast;

        private bool _isLoading;
        private bool _hasStatusMessage;
        private string _statusMessage = string.Empty;
        private bool _isErrorStatus;
        private int _totalCompanies;
        private int _totalDepartments;
        private int _totalPositions;
        private int _totalEmployees;
        private In_OrgTreeNode? _selectedNode;

        private List<En_EmployeeProfile> _allEmployees = new();

        public bool IsLoading { get => _isLoading; private set => SetProperty(ref _isLoading, value); }
        public bool HasStatusMessage { get => _hasStatusMessage; set => SetProperty(ref _hasStatusMessage, value); }
        public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
        public bool IsErrorStatus { get => _isErrorStatus; private set => SetProperty(ref _isErrorStatus, value); }
        public int TotalCompanies { get => _totalCompanies; private set => SetProperty(ref _totalCompanies, value); }
        public int TotalDepartments { get => _totalDepartments; private set => SetProperty(ref _totalDepartments, value); }
        public int TotalPositions { get => _totalPositions; private set => SetProperty(ref _totalPositions, value); }
        public int TotalEmployees { get => _totalEmployees; private set => SetProperty(ref _totalEmployees, value); }

        public ObservableCollection<In_OrgTreeNode> TreeRoots { get; } = new();
        public ObservableCollection<En_CompanyPosition> Positions { get; } = new();
        public ObservableCollection<En_EmployeeProfile> NodeEmployees { get; } = new();

        public In_OrgTreeNode? SelectedNode
        {
            get => _selectedNode;
            set
            {
                if (SetProperty(ref _selectedNode, value))
                {
                    OnPropertyChanged(nameof(CanSwitchToSelectedCompany));
                    RefreshNodeEmployees();
                }
            }
        }

        public bool CanSwitchToSelectedCompany =>
            SelectedNode is not null &&
            !string.IsNullOrWhiteSpace(SelectedNode.CompanyId) &&
            !string.Equals(SelectedNode.CompanyId, _session.ActiveCompanyId, StringComparison.OrdinalIgnoreCase);

        public ICommand RefreshCommand { get; }
        public ICommand SelectNodeCommand { get; }
        public ICommand SwitchToSelectedCompanyCommand { get; }
        public ICommand OpenEmployeeDetailCommand { get; }

        public event Action<string>? SwitchCompanyRequested;
        public event Action<string>? OpenEmployeeDetailRequested;

        public OrgChartViewModel(In_HrmApiClient apiClient, In_HrmSessionStore session, In_ToastService? toastService = null)
        {
            _apiClient = apiClient;
            _session = session;
            _toast = toastService ?? ToastService.Default;
            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            SelectNodeCommand = new RelayCommand<object>(p => { if (p is In_OrgTreeNode node) SelectedNode = node; });
            SwitchToSelectedCompanyCommand = new RelayCommand<object>(_ =>
            {
                if (CanSwitchToSelectedCompany && SelectedNode is not null)
                    SwitchCompanyRequested?.Invoke(SelectedNode.CompanyId);
            });
            OpenEmployeeDetailCommand = new RelayCommand<object>(p =>
            {
                string? id = (p as En_EmployeeProfile)?.IdEmployee ?? p as string;
                if (!string.IsNullOrWhiteSpace(id)) OpenEmployeeDetailRequested?.Invoke(id);
            });
        }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            IsLoading = true;
            HasStatusMessage = false;
            try
            {
                Task<(string ActiveCompanyId, List<En_Company> Companies)> compTask = _apiClient.GetMyCompaniesAsync(ct);
                Task<List<En_Department>> deptTask = _apiClient.GetDepartmentsAsync(ct);
                Task<List<En_CompanyPosition>> posTask = _apiClient.GetPositionsAsync(ct);
                Task<List<En_EmployeeProfile>> empTask = _apiClient.GetEmployeesAsync(null, null, ct);
                await Task.WhenAll(compTask, deptTask, posTask, empTask);

                List<En_Company> companies = compTask.Result.Companies;
                List<En_Department> departments = deptTask.Result;
                List<En_CompanyPosition> positions = posTask.Result;
                _allEmployees = empTask.Result;

                TotalCompanies = companies.Count;
                TotalDepartments = departments.Count;
                TotalPositions = positions.Count;
                TotalEmployees = _allEmployees.Count;

                Positions.Clear();
                foreach (En_CompanyPosition p in positions) Positions.Add(p);

                BuildOrgTree(companies, departments);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Không thể tải sơ đồ tổ chức: {ex.Message}";
                IsErrorStatus = true;
                HasStatusMessage = true;
                // Thay đổi: Hiện lỗi tải sơ đồ tổ chức bằng Toast nổi.
                _toast.Error(StatusMessage, "Sơ đồ tổ chức");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void BuildOrgTree(List<En_Company> companies, List<En_Department> departments)
        {
            TreeRoots.Clear();
            Dictionary<string, En_OrgTreeNode> companyNodes = new(StringComparer.OrdinalIgnoreCase);

            foreach (En_Company c in companies)
            {
                int empCount = _allEmployees.Count(e => string.Equals(e.CompanyId, c.Id, StringComparison.OrdinalIgnoreCase));
                bool isActive = string.Equals(c.Id, _session.ActiveCompanyId, StringComparison.OrdinalIgnoreCase);
                companyNodes[c.Id] = new En_OrgTreeNode
                {
                    NodeId = c.Id,
                    NodeType = "Company",
                    Title = isActive ? $"{c.DisplayName} ★" : c.DisplayName,
                    Subtitle = $"Mã: {c.CompanyCode ?? c.Id} • {(string.IsNullOrWhiteSpace(c.ParentCompanyId) ? "Công ty mẹ" : "Công ty con")} • {empCount} nhân sự",
                    CompanyId = c.Id,
                    EmployeeCount = empCount,
                    IsExpanded = true
                };
            }

            // Gắn phòng ban vào đúng công ty đang làm việc.
            Dictionary<string, En_OrgTreeNode> deptNodes = new(StringComparer.OrdinalIgnoreCase);
            foreach (En_Department d in departments)
            {
                int empCount = _allEmployees.Count(e => string.Equals(e.IdDepartment, d.Id, StringComparison.OrdinalIgnoreCase));
                deptNodes[d.Id] = new En_OrgTreeNode
                {
                    NodeId = d.Id,
                    NodeType = "Department",
                    Title = d.DisplayName,
                    Subtitle = $"Phòng ban • {d.DepartmentCode ?? d.Id} • {empCount} nhân sự",
                    CompanyId = string.IsNullOrWhiteSpace(d.CompanyId) ? _session.ActiveCompanyId : d.CompanyId,
                    DepartmentId = d.Id,
                    EmployeeCount = empCount,
                    IsExpanded = true
                };
            }

            foreach (En_Department d in departments)
            {
                En_OrgTreeNode node = deptNodes[d.Id];
                if (!string.IsNullOrWhiteSpace(d.ParentDepartmentId) && deptNodes.TryGetValue(d.ParentDepartmentId, out En_OrgTreeNode? parentDept))
                    parentDept.Children.Add(node);
                else if (companyNodes.TryGetValue(node.CompanyId, out En_OrgTreeNode? compNode))
                    compNode.Children.Add(node);
            }

            foreach (En_Company c in companies)
            {
                En_OrgTreeNode node = companyNodes[c.Id];
                if (!string.IsNullOrWhiteSpace(c.ParentCompanyId) && companyNodes.TryGetValue(c.ParentCompanyId, out En_OrgTreeNode? parentComp))
                    parentComp.Children.Add(node);
                else
                    TreeRoots.Add(node);
            }

            SelectedNode = companyNodes.TryGetValue(_session.ActiveCompanyId, out En_OrgTreeNode? activeNode)
                ? activeNode
                : TreeRoots.FirstOrDefault();
        }

        private void RefreshNodeEmployees()
        {
            NodeEmployees.Clear();
            if (SelectedNode is null) return;
            IEnumerable<En_EmployeeProfile> matched = !string.IsNullOrWhiteSpace(SelectedNode.DepartmentId)
                ? _allEmployees.Where(e => string.Equals(e.IdDepartment, SelectedNode.DepartmentId, StringComparison.OrdinalIgnoreCase))
                : _allEmployees.Where(e => string.Equals(e.CompanyId, SelectedNode.CompanyId, StringComparison.OrdinalIgnoreCase));
            foreach (En_EmployeeProfile e in matched) NodeEmployees.Add(e);
        }
    }
}
