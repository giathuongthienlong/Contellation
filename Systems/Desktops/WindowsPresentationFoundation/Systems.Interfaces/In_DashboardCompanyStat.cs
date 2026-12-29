// Thêm mới: Giao diện dòng thống kê nhân sự & tỷ lệ đúng giờ theo từng công ty con trên Dashboard 01.2.
namespace Systems.Interfaces
{
    /// <summary>
    /// Thông số phân bổ nhân sự và chấm công của một đơn vị trong cây đa công ty.
    /// </summary>
    public interface In_DashboardCompanyStat
    {
        /// <summary>Mã công ty.</summary>
        string CompanyId { get; set; }

        /// <summary>Tên hiển thị của công ty / đơn vị.</summary>
        string CompanyName { get; set; }

        /// <summary>Số lượng nhân sự thuộc đơn vị.</summary>
        int EmployeeCount { get; set; }

        /// <summary>Tỷ lệ đi làm đúng giờ (%).</summary>
        double OnTimeRate { get; set; }

        /// <summary>Chuỗi tóm tắt hiển thị bên phải thanh tiến độ.</summary>
        string SummaryText { get; set; }

        /// <summary>Tỷ lệ độ rộng thanh tiến độ (0 đến 100).</summary>
        double ProgressPercent { get; set; }

        /// <summary>Chỉ số thứ tự màu (0: Xanh dương, 1: Đỏ nhấn, 2: Xanh lá).</summary>
        int BarColorIndex { get; set; }
    }
}
