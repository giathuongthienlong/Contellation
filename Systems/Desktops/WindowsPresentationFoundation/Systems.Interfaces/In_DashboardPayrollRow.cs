// Thêm mới: Giao diện dòng tóm tắt Kỳ lương & KPI theo đơn vị trên Dashboard 01.2.
using Systems.Interfaces.Enums;

namespace Systems.Interfaces
{
    /// <summary>
    /// Dòng tổng hợp quỹ lương, bảo hiểm, thuế TNCN và KPI trung bình theo đơn vị.
    /// </summary>
    public interface In_DashboardPayrollRow
    {
        /// <summary>Tên đơn vị / công ty.</summary>
        string UnitName { get; set; }

        /// <summary>Số nhân viên có bảng lương trong kỳ.</summary>
        int EmployeeCount { get; set; }

        /// <summary>Chuỗi định dạng quỹ lương Gross (VNĐ).</summary>
        string GrossSalaryText { get; set; }

        /// <summary>Chuỗi định dạng tổng BHXH/BHYT/BHTN phần nhân viên.</summary>
        string InsuranceText { get; set; }

        /// <summary>Chuỗi định dạng thuế TNCN.</summary>
        string PitText { get; set; }

        /// <summary>Chuỗi điểm KPI trung bình (ví dụ 9.1 / 10 (4.6★)).</summary>
        string AvgKpiText { get; set; }

        /// <summary>Trạng thái kỳ lương (Đang tính, Đã khóa công, Đã chốt).</summary>
        string StatusText { get; set; }

        /// <summary>Nhóm màu ngữ nghĩa của trạng thái.</summary>
        E_BadgeStatusKind StatusKind { get; set; }
    }
}
