// Thêm mới: Giao diện lựa chọn phân hệ (HRM / CRM) trên màn hình 01.1 và 01.2.
namespace Systems.Interfaces
{
    /// <summary>
    /// Tùy chọn phân hệ truy cập theo quyền tài khoản (HRM, CRM...).
    /// </summary>
    public interface In_ModuleOption
    {
        /// <summary>Mã phân hệ (HRM, CRM).</summary>
        string ModuleCode { get; set; }

        /// <summary>Tên đầy đủ (HRM — Nhân sự, CRM — Khách hàng).</summary>
        string DisplayName { get; set; }

        /// <summary>Tên ngắn cho thanh chuyển đổi sidebar (HRM, CRM).</summary>
        string ShortName { get; set; }

        /// <summary>Chuỗi trạng thái quyền (Đã cấp quyền ✓ / Chưa cấp quyền).</summary>
        string StatusText { get; set; }

        /// <summary>Tài khoản có được cấp quyền phân hệ này hay không.</summary>
        bool IsAllowed { get; set; }

        /// <summary>Phân hệ có đang được chọn hay không.</summary>
        bool IsSelected { get; set; }
    }
}
