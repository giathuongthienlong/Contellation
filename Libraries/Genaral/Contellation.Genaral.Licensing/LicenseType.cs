// Thêm mới: Liệt kê các loại giấy phép phần mềm phổ biến dùng để sinh tệp LICENSE cho dự án.
namespace Contellation.Genaral.Licensing
{
    /// <summary>
    /// Các loại giấy phép phần mềm được hỗ trợ bởi <see cref="LicenseGenerator"/>.
    /// </summary>
    public enum LicenseType
    {
        /// <summary>Giấy phép MIT (mã nguồn mở tự do, ngắn gọn).</summary>
        Mit,

        /// <summary>Giấy phép Apache 2.0 (mã nguồn mở, có điều khoản cấp quyền sáng chế).</summary>
        Apache2,

        /// <summary>Giấy phép BSD 2-Clause ("Simplified").</summary>
        Bsd2Clause,

        /// <summary>Giấy phép BSD 3-Clause ("New" / "Revised").</summary>
        Bsd3Clause,

        /// <summary>Giấy phép GNU GPL v3.0 (copyleft mạnh).</summary>
        Gpl3,

        /// <summary>Giấy phép GNU LGPL v3.0 (copyleft yếu cho thư viện).</summary>
        Lgpl3,

        /// <summary>Giấy phép Mozilla Public License 2.0 (copyleft theo từng tệp).</summary>
        Mpl2,

        /// <summary>The Unlicense (phát hành vào phạm vi công cộng).</summary>
        Unlicense,

        /// <summary>Giấy phép độc quyền / mã nguồn đóng (thương mại, bảo lưu mọi quyền).</summary>
        Proprietary
    }
}
