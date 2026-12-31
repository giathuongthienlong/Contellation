// Thay đổi: Bổ sung 8 mã màn hình trang 02 - Operations (04.1 đến 06.2) vào enum điều hướng khung chính.
namespace Systems.Interfaces.Enums
{
    /// <summary>
    /// Danh sách các màn hình HRM điều hướng bên trong khung chính.
    /// </summary>
    public enum E_HrmScreenKey
    {
        Dashboard = 0,
        EmployeeList = 1,
        EmployeeDetail = 2,
        EmployeeResume = 3,
        OrgChart = 4,
        ShiftSetup = 5,
        ScheduleAttendance = 6,
        AttendanceRequests = 7,
        PermissionsFallback = 8,
        // Thêm mới: 8 màn hình Operations (04.1–06.2).
        TodoKanban = 9,
        PayrollVn = 10,
        KpiEvaluation = 11,
        Violations = 12,
        Rewards = 13,
        ContractsAssetsTraining = 14,
        Permissions = 15,
        InternalChat = 16,
        // Thêm mới: Màn hình 03.4 Máy chấm công & Wi-Fi nội bộ và 03.5 Kiosk & QR chấm công.
        AttendanceDevices = 17,
        AttendanceKioskQr = 18
    }
}
