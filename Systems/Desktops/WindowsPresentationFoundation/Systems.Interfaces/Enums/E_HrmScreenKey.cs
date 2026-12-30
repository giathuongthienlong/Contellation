// Thêm mới: Enum định danh màn hình đang hiển thị trong vùng nội dung của 01.2 Main Shell.
namespace Systems.Interfaces.Enums
{
    /// <summary>
    /// Danh sách các màn hình Core HRM điều hướng bên trong khung chính.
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
        PermissionsFallback = 8
    }
}
