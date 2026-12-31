// Thêm mới: ViewModel màn hình 03.4 quản lý máy chấm công (ZKTeco TCP 4370 / nhập file CSV/TXT), ánh xạ nhân sự, lịch sử đồng bộ và Wi-Fi nội bộ.
using Contellation.Custom.Interfaces.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.General;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using Systems.Interfaces;

namespace Systems.ViewModels
{
    public sealed class AttendanceDevicesViewModel : OnChanged, In_AttendanceDevicesViewModel
    {
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;
        private readonly In_FileDialogService _fileDialog;
        private readonly In_ToastService? _toast;

        private bool _isLoading;
        private int _selectedTabIndex;
        private string _statusMessage = "Sẵn sàng quản lý máy chấm công và cấu hình Wi-Fi nội bộ.";

        private En_AttendanceDevice? _selectedDevice;
        private string _deviceCode = string.Empty;
        private string _deviceName = string.Empty;
        private string _deviceIp = "192.168.1.201";
        private string _devicePort = "4370";
        private string _deviceSerial = string.Empty;
        private string _deviceLocation = string.Empty;
        private string _deviceCommKey = "0";
        private string _deviceSyncInterval = "30";
        private bool _deviceAutoSync;

        private string _mapDeviceUserId = string.Empty;
        private En_EmployeeProfile? _selectedMapEmployee;
        private string _mapNote = string.Empty;

        private En_CompanyWifiRule? _selectedWifiRule;
        private string _wifiRuleName = string.Empty;
        private string _wifiSsid = string.Empty;
        private string _wifiBssid = string.Empty;
        private string _wifiIpCidr = "192.168.1.0/24";
        private string _wifiLocation = string.Empty;

        public AttendanceDevicesViewModel(
            In_HrmApiClient apiClient,
            In_HrmSessionStore session,
            In_FileDialogService fileDialog,
            In_ToastService? toast = null)
        {
            _apiClient = apiClient;
            _session = session;
            _fileDialog = fileDialog;
            _toast = toast;

            RefreshCommand = new RelayCommand<object>(_ => _ = LoadAsync());
            SaveDeviceCommand = new RelayCommand<object>(_ => _ = SaveDeviceAsync());
            DeleteDeviceCommand = new RelayCommand<object>(_ => _ = DeleteDeviceAsync());
            TestConnectionCommand = new RelayCommand<object>(_ => _ = TestConnectionAsync());
            SyncDeviceCommand = new RelayCommand<object>(_ => _ = SyncDeviceAsync());
            ImportFileCommand = new RelayCommand<object>(_ => _ = ImportFileAsync());
            SaveUserMapCommand = new RelayCommand<object>(_ => _ = SaveUserMapAsync());
            DeleteUserMapCommand = new RelayCommand<object>(p => _ = DeleteUserMapAsync(p as En_AttendanceDeviceUserMap));
            SaveWifiRuleCommand = new RelayCommand<object>(_ => _ = SaveWifiRuleAsync());
            DeleteWifiRuleCommand = new RelayCommand<object>(_ => _ = DeleteWifiRuleAsync());
        }

        public bool IsLoading { get => _isLoading; private set { _isLoading = value; OnPropertyChanged(); } }
        public int SelectedTabIndex { get => _selectedTabIndex; set { _selectedTabIndex = value; OnPropertyChanged(); } }
        public string StatusMessage { get => _statusMessage; private set { _statusMessage = value; OnPropertyChanged(); } }

        public ObservableCollection<En_AttendanceDevice> Devices { get; } = new();
        public En_AttendanceDevice? SelectedDevice
        {
            get => _selectedDevice;
            set
            {
                _selectedDevice = value;
                OnPropertyChanged();
                if (value is not null)
                {
                    DeviceCode = value.DeviceCode;
                    DeviceName = value.DeviceName;
                    DeviceIp = value.IpAddress ?? string.Empty;
                    DevicePort = value.Port.ToString();
                    DeviceSerial = value.SerialNumber ?? string.Empty;
                    DeviceLocation = value.Location ?? string.Empty;
                    DeviceCommKey = value.CommKey.ToString();
                    DeviceSyncInterval = value.SyncIntervalMinutes.ToString();
                    DeviceAutoSync = value.AutoSyncEnabled;
                    _ = LoadUserMapsForSelectedDeviceAsync();
                }
            }
        }

        public string DeviceCode { get => _deviceCode; set { _deviceCode = value; OnPropertyChanged(); } }
        public string DeviceName { get => _deviceName; set { _deviceName = value; OnPropertyChanged(); } }
        public string DeviceIp { get => _deviceIp; set { _deviceIp = value; OnPropertyChanged(); } }
        public string DevicePort { get => _devicePort; set { _devicePort = value; OnPropertyChanged(); } }
        public string DeviceSerial { get => _deviceSerial; set { _deviceSerial = value; OnPropertyChanged(); } }
        public string DeviceLocation { get => _deviceLocation; set { _deviceLocation = value; OnPropertyChanged(); } }
        public string DeviceCommKey { get => _deviceCommKey; set { _deviceCommKey = value; OnPropertyChanged(); } }
        public string DeviceSyncInterval { get => _deviceSyncInterval; set { _deviceSyncInterval = value; OnPropertyChanged(); } }
        public bool DeviceAutoSync { get => _deviceAutoSync; set { _deviceAutoSync = value; OnPropertyChanged(); } }

        public ObservableCollection<En_AttendanceDeviceUserMap> UserMaps { get; } = new();
        public ObservableCollection<En_EmployeeProfile> Employees { get; } = new();
        public string MapDeviceUserId { get => _mapDeviceUserId; set { _mapDeviceUserId = value; OnPropertyChanged(); } }
        public En_EmployeeProfile? SelectedMapEmployee { get => _selectedMapEmployee; set { _selectedMapEmployee = value; OnPropertyChanged(); } }
        public string MapNote { get => _mapNote; set { _mapNote = value; OnPropertyChanged(); } }

        public ObservableCollection<En_AttendanceImportLog> ImportLogs { get; } = new();

        public ObservableCollection<En_CompanyWifiRule> WifiRules { get; } = new();
        public En_CompanyWifiRule? SelectedWifiRule
        {
            get => _selectedWifiRule;
            set
            {
                _selectedWifiRule = value;
                OnPropertyChanged();
                if (value is not null)
                {
                    WifiRuleName = value.RuleName;
                    WifiSsid = value.WifiSsid ?? string.Empty;
                    WifiBssid = value.WifiBssid ?? string.Empty;
                    WifiIpCidr = value.AllowedIpCidr ?? string.Empty;
                    WifiLocation = value.Location ?? string.Empty;
                }
            }
        }
        public string WifiRuleName { get => _wifiRuleName; set { _wifiRuleName = value; OnPropertyChanged(); } }
        public string WifiSsid { get => _wifiSsid; set { _wifiSsid = value; OnPropertyChanged(); } }
        public string WifiBssid { get => _wifiBssid; set { _wifiBssid = value; OnPropertyChanged(); } }
        public string WifiIpCidr { get => _wifiIpCidr; set { _wifiIpCidr = value; OnPropertyChanged(); } }
        public string WifiLocation { get => _wifiLocation; set { _wifiLocation = value; OnPropertyChanged(); } }

        public ICommand RefreshCommand { get; }
        public ICommand SaveDeviceCommand { get; }
        public ICommand DeleteDeviceCommand { get; }
        public ICommand TestConnectionCommand { get; }
        public ICommand SyncDeviceCommand { get; }
        public ICommand ImportFileCommand { get; }
        public ICommand SaveUserMapCommand { get; }
        public ICommand DeleteUserMapCommand { get; }
        public ICommand SaveWifiRuleCommand { get; }
        public ICommand DeleteWifiRuleCommand { get; }

        public async Task LoadAsync(CancellationToken ct = default)
        {
            IsLoading = true;
            try
            {
                Task<List<En_AttendanceDevice>> devTask = _apiClient.GetAttendanceDevicesAsync(ct);
                Task<List<En_AttendanceImportLog>> logTask = _apiClient.GetAttendanceImportLogsAsync(null, ct);
                Task<List<En_CompanyWifiRule>> wifiTask = _apiClient.GetCompanyWifiRulesAsync(ct);
                Task<List<En_EmployeeProfile>> empTask = _apiClient.GetEmployeesAsync(null, null, ct);

                await Task.WhenAll(devTask, logTask, wifiTask, empTask);

                Devices.Clear();
                foreach (En_AttendanceDevice d in devTask.Result) Devices.Add(d);

                ImportLogs.Clear();
                foreach (En_AttendanceImportLog l in logTask.Result) ImportLogs.Add(l);

                WifiRules.Clear();
                foreach (En_CompanyWifiRule w in wifiTask.Result) WifiRules.Add(w);

                Employees.Clear();
                foreach (En_EmployeeProfile e in empTask.Result) Employees.Add(e);

                if (SelectedDevice is null && Devices.Count > 0)
                    SelectedDevice = Devices[0];
                else if (SelectedDevice is not null)
                    await LoadUserMapsForSelectedDeviceAsync(ct);

                StatusMessage = $"Đã tải {Devices.Count} máy chấm công, {WifiRules.Count} quy tắc Wi-Fi nội bộ và {ImportLogs.Count} lượt đồng bộ.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Lỗi tải dữ liệu: {ex.Message}";
                _toast?.Error("Không thể tải dữ liệu máy chấm công", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadUserMapsForSelectedDeviceAsync(CancellationToken ct = default)
        {
            if (SelectedDevice is null) return;
            try
            {
                List<En_AttendanceDeviceUserMap> maps = await _apiClient.GetDeviceUserMapsAsync(SelectedDevice.Id, ct);
                UserMaps.Clear();
                foreach (En_AttendanceDeviceUserMap m in maps) UserMaps.Add(m);
            }
            catch (Exception ex)
            {
                _toast?.Warning("Không thể tải ánh xạ nhân sự", ex.Message);
            }
        }

        private async Task SaveDeviceAsync()
        {
            if (string.IsNullOrWhiteSpace(DeviceCode) || string.IsNullOrWhiteSpace(DeviceName))
            {
                _toast?.Warning("Thiếu thông tin", "Vui lòng nhập mã máy và tên máy chấm công.");
                return;
            }
            try
            {
                var dto = new En_AttendanceDevice
                {
                    Id = SelectedDevice?.Id ?? string.Empty,
                    CompanyId = _session.ActiveCompanyId ?? "CMP_A",
                    DeviceCode = DeviceCode.Trim(),
                    DeviceName = DeviceName.Trim(),
                    Protocol = "ZKTeco",
                    IpAddress = DeviceIp.Trim(),
                    Port = int.TryParse(DevicePort, out int port) ? port : 4370,
                    SerialNumber = string.IsNullOrWhiteSpace(DeviceSerial) ? null : DeviceSerial.Trim(),
                    Location = string.IsNullOrWhiteSpace(DeviceLocation) ? null : DeviceLocation.Trim(),
                    CommKey = int.TryParse(DeviceCommKey, out int ck) ? ck : 0,
                    SyncIntervalMinutes = int.TryParse(DeviceSyncInterval, out int iv) ? Math.Max(1, iv) : 30,
                    AutoSyncEnabled = DeviceAutoSync,
                    IsActive = true
                };

                if (SelectedDevice is null || string.IsNullOrWhiteSpace(SelectedDevice.Id))
                    await _apiClient.CreateAttendanceDeviceAsync(dto);
                else
                    await _apiClient.UpdateAttendanceDeviceAsync(SelectedDevice.Id, dto);

                _toast?.Success("Đã lưu máy chấm công", $"{dto.DeviceName} ({dto.IpAddress}:{dto.Port})");
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Lưu máy chấm công thất bại", ex.Message);
            }
        }

        private async Task DeleteDeviceAsync()
        {
            if (SelectedDevice is null) return;
            try
            {
                await _apiClient.DeleteAttendanceDeviceAsync(SelectedDevice.Id);
                _toast?.Success("Đã xóa máy chấm công", SelectedDevice.DeviceName);
                SelectedDevice = null;
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Xóa máy chấm công thất bại", ex.Message);
            }
        }

        private async Task TestConnectionAsync()
        {
            if (SelectedDevice is null)
            {
                _toast?.Warning("Chưa chọn máy", "Vui lòng chọn máy chấm công cần kiểm tra kết nối.");
                return;
            }
            IsLoading = true;
            try
            {
                var (ok, msg) = await _apiClient.TestAttendanceDeviceAsync(SelectedDevice.Id);
                StatusMessage = msg;
                if (ok) _toast?.Success("Kết nối máy chấm công thành công", msg);
                else _toast?.Warning("Kết nối máy chấm công thất bại", msg);
            }
            catch (Exception ex)
            {
                _toast?.Error("Lỗi kiểm tra kết nối", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SyncDeviceAsync()
        {
            if (SelectedDevice is null)
            {
                _toast?.Warning("Chưa chọn máy", "Vui lòng chọn máy chấm công cần đồng bộ.");
                return;
            }
            IsLoading = true;
            try
            {
                En_AttendanceImportLog log = await _apiClient.SyncAttendanceDeviceAsync(SelectedDevice.Id);
                string summary = $"Tổng {log.TotalRows} | Mới: {log.ImportedRows} | Trùng: {log.DuplicateRows} | Lỗi: {log.FailedRows}";
                StatusMessage = $"Đồng bộ {SelectedDevice.DeviceName}: {summary}";
                if (log.Status == "Failed") _toast?.Warning("Đồng bộ gặp lỗi", log.ErrorSummary ?? summary);
                else _toast?.Success("Đồng bộ máy chấm công hoàn tất", summary);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Đồng bộ máy chấm công thất bại", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ImportFileAsync()
        {
            string? path = _fileDialog.ShowOpenFileDialog(
                "Tệp dữ liệu chấm công (*.csv;*.txt;*.dat)|*.csv;*.txt;*.dat|Tất cả tệp (*.*)|*.*",
                "Chọn tệp chấm công xuất từ máy");
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;

            IsLoading = true;
            try
            {
                string content = await File.ReadAllTextAsync(path);
                En_AttendanceImportLog log = await _apiClient.ImportAttendanceFileAsync(new En_AttendanceFileImportRequest
                {
                    DeviceId = SelectedDevice?.Id,
                    FileName = Path.GetFileName(path),
                    FileContent = content
                });
                string summary = $"Tệp {Path.GetFileName(path)} — Mới: {log.ImportedRows}, Trùng: {log.DuplicateRows}, Lỗi: {log.FailedRows}";
                StatusMessage = summary;
                _toast?.Success("Nhập tệp chấm công hoàn tất", summary);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Nhập tệp chấm công thất bại", ex.Message);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SaveUserMapAsync()
        {
            if (SelectedDevice is null || string.IsNullOrWhiteSpace(MapDeviceUserId) || SelectedMapEmployee is null)
            {
                _toast?.Warning("Thiếu thông tin", "Chọn máy chấm công, nhập mã trên máy và chọn nhân sự tương ứng.");
                return;
            }
            try
            {
                await _apiClient.UpsertDeviceUserMapAsync(new En_AttendanceDeviceUserMap
                {
                    DeviceId = SelectedDevice.Id,
                    DeviceUserId = MapDeviceUserId.Trim(),
                    IdEmployee = SelectedMapEmployee.IdEmployee,
                    Note = string.IsNullOrWhiteSpace(MapNote) ? null : MapNote.Trim()
                });
                MapDeviceUserId = string.Empty;
                MapNote = string.Empty;
                _toast?.Success("Đã lưu ánh xạ", "Đã liên kết mã chấm công với nhân sự.");
                await LoadUserMapsForSelectedDeviceAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Lưu ánh xạ thất bại", ex.Message);
            }
        }

        private async Task DeleteUserMapAsync(En_AttendanceDeviceUserMap? map)
        {
            if (map is null) return;
            try
            {
                await _apiClient.DeleteDeviceUserMapAsync(map.Id);
                _toast?.Success("Đã xóa ánh xạ", $"Đã gỡ mã chấm công {map.DeviceUserId}.");
                await LoadUserMapsForSelectedDeviceAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Xóa ánh xạ thất bại", ex.Message);
            }
        }

        private async Task SaveWifiRuleAsync()
        {
            if (string.IsNullOrWhiteSpace(WifiRuleName))
            {
                _toast?.Warning("Thiếu tên quy tắc", "Vui lòng nhập tên quy tắc Wi-Fi nội bộ.");
                return;
            }
            try
            {
                var dto = new En_CompanyWifiRule
                {
                    Id = SelectedWifiRule?.Id ?? string.Empty,
                    CompanyId = _session.ActiveCompanyId ?? "CMP_A",
                    RuleName = WifiRuleName.Trim(),
                    WifiSsid = string.IsNullOrWhiteSpace(WifiSsid) ? null : WifiSsid.Trim(),
                    WifiBssid = string.IsNullOrWhiteSpace(WifiBssid) ? null : WifiBssid.Trim(),
                    AllowedIpCidr = string.IsNullOrWhiteSpace(WifiIpCidr) ? null : WifiIpCidr.Trim(),
                    Location = string.IsNullOrWhiteSpace(WifiLocation) ? null : WifiLocation.Trim(),
                    IsActive = true
                };
                if (SelectedWifiRule is null || string.IsNullOrWhiteSpace(SelectedWifiRule.Id))
                    await _apiClient.CreateCompanyWifiRuleAsync(dto);
                else
                    await _apiClient.UpdateCompanyWifiRuleAsync(SelectedWifiRule.Id, dto);

                _toast?.Success("Đã lưu cấu hình Wi-Fi nội bộ", dto.RuleName);
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Lưu cấu hình Wi-Fi thất bại", ex.Message);
            }
        }

        private async Task DeleteWifiRuleAsync()
        {
            if (SelectedWifiRule is null) return;
            try
            {
                await _apiClient.DeleteCompanyWifiRuleAsync(SelectedWifiRule.Id);
                _toast?.Success("Đã xóa quy tắc Wi-Fi", SelectedWifiRule.RuleName);
                SelectedWifiRule = null;
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _toast?.Error("Xóa quy tắc Wi-Fi thất bại", ex.Message);
            }
        }
    }
}
