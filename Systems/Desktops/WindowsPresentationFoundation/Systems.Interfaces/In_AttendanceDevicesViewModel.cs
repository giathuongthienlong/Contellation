// Thêm mới: Interface ViewModel cho màn hình 03.4 Máy chấm công & Cấu hình Wi-Fi nội bộ.
using Contellation.Custom.Interfaces.Control;
using DTO.HRM;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Systems.Interfaces
{
    public interface In_AttendanceDevicesViewModel
    {
        bool IsLoading { get; }
        int SelectedTabIndex { get; set; }
        string StatusMessage { get; }

        // Tab 1: Máy chấm công
        ObservableCollection<En_AttendanceDevice> Devices { get; }
        En_AttendanceDevice? SelectedDevice { get; set; }
        string DeviceCode { get; set; }
        string DeviceName { get; set; }
        string DeviceIp { get; set; }
        string DevicePort { get; set; }
        string DeviceSerial { get; set; }
        string DeviceLocation { get; set; }
        string DeviceCommKey { get; set; }
        string DeviceSyncInterval { get; set; }
        bool DeviceAutoSync { get; set; }

        // Tab 2: Ánh xạ mã chấm công -> nhân sự
        ObservableCollection<En_AttendanceDeviceUserMap> UserMaps { get; }
        ObservableCollection<En_EmployeeProfile> Employees { get; }
        string MapDeviceUserId { get; set; }
        En_EmployeeProfile? SelectedMapEmployee { get; set; }
        string MapNote { get; set; }

        // Tab 3: Lịch sử đồng bộ & lỗi
        ObservableCollection<En_AttendanceImportLog> ImportLogs { get; }

        // Tab 4: Cấu hình Wi-Fi nội bộ
        ObservableCollection<En_CompanyWifiRule> WifiRules { get; }
        En_CompanyWifiRule? SelectedWifiRule { get; set; }
        string WifiRuleName { get; set; }
        string WifiSsid { get; set; }
        string WifiBssid { get; set; }
        string WifiIpCidr { get; set; }
        string WifiLocation { get; set; }

        ICommand RefreshCommand { get; }
        ICommand SaveDeviceCommand { get; }
        ICommand DeleteDeviceCommand { get; }
        ICommand TestConnectionCommand { get; }
        ICommand SyncDeviceCommand { get; }
        ICommand ImportFileCommand { get; }
        ICommand SaveUserMapCommand { get; }
        ICommand DeleteUserMapCommand { get; }
        ICommand SaveWifiRuleCommand { get; }
        ICommand DeleteWifiRuleCommand { get; }

        Task LoadAsync(CancellationToken ct = default);
    }
}
