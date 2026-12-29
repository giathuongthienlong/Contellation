// Thêm mới: Giao diện dữ liệu tổng hợp cho toàn bộ màn hình Dashboard 01.2.
namespace Systems.Interfaces
{
    /// <summary>
    /// Dữ liệu tổng hợp hiển thị trên màn hình 01.2 Tổng quan Quản trị Nhân sự.
    /// </summary>
    public interface In_DashboardSummary
    {
        /// <summary>Nhãn kỳ công / kỳ lương hiện hành (ví dụ Tháng 12/2026).</summary>
        string PeriodLabel { get; set; }

        /// <summary>Chuỗi cảnh báo nhanh cho InfoBar màu vàng.</summary>
        string QuickAlertMessage { get; set; }

        /// <summary>Có hiển thị thanh cảnh báo nhanh hay không.</summary>
        bool HasQuickAlert { get; set; }

        /// <summary>Tiêu đề thẻ 1 (kèm phạm vi công ty đang xem).</summary>
        string TotalEmployeesTitle { get; set; }

        /// <summary>Giá trị số nhân sự thẻ 1.</summary>
        string TotalEmployeesValue { get; set; }

        /// <summary>Phụ đề thẻ 1 (nhân sự mới trong tháng).</summary>
        string TotalEmployeesSubtext { get; set; }

        /// <summary>Giá trị chấm công hôm nay thẻ 2 (ví dụ 236 / 248).</summary>
        string TodayAttendanceValue { get; set; }

        /// <summary>Phụ đề chấm công hôm nay thẻ 2.</summary>
        string TodayAttendanceSubtext { get; set; }

        /// <summary>Giá trị To-do Task đang chạy thẻ 3.</summary>
        string ActiveTasksValue { get; set; }

        /// <summary>Phụ đề To-do Task thẻ 3.</summary>
        string ActiveTasksSubtext { get; set; }

        /// <summary>Giá trị vi phạm tháng này thẻ 4.</summary>
        string MonthlyViolationsValue { get; set; }

        /// <summary>Phụ đề vi phạm tháng này thẻ 4.</summary>
        string MonthlyViolationsSubtext { get; set; }

        /// <summary>Danh sách phân bổ nhân sự và chấm công theo công ty con.</summary>
        IReadOnlyList<In_DashboardCompanyStat> CompanyStats { get; set; }

        /// <summary>Danh sách phê duyệt nhanh (đơn từ, vi phạm, task).</summary>
        IReadOnlyList<In_DashboardApprovalItem> QuickApprovals { get; set; }

        /// <summary>Danh sách tóm tắt kỳ lương và KPI.</summary>
        IReadOnlyList<In_DashboardPayrollRow> PayrollRows { get; set; }

        /// <summary>Thông báo lỗi tổng hợp nếu có endpoint không truy cập được hoặc gặp lỗi mạng.</summary>
        string? WarningOrErrorMessage { get; set; }
    }
}
