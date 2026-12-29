// Thêm mới: Giao diện lựa chọn công ty trong ComboBox đa công ty (01.1 Login & 01.2 Shell).
namespace Systems.Interfaces
{
    /// <summary>
    /// Tùy chọn công ty hiển thị trong danh sách chuyển đổi đa công ty.
    /// </summary>
    public interface In_CompanyOption
    {
        /// <summary>Mã công ty (CMP_A, CMP_AB, CMP_AC...).</summary>
        string CompanyId { get; set; }

        /// <summary>Mã code ngắn gọn của công ty.</summary>
        string CompanyCode { get; set; }

        /// <summary>Tên đầy đủ của công ty.</summary>
        string DisplayName { get; set; }

        /// <summary>Nhãn hiển thị trên màn hình đăng nhập (kèm phạm vi xem).</summary>
        string LoginDisplayText { get; set; }

        /// <summary>Nhãn gọn hiển thị trên thanh tiêu đề Main Shell.</summary>
        string ShellDisplayText { get; set; }
    }
}
