// Thêm mới: Thông tin mô tả ngắn gọn và mã SPDX của từng loại giấy phép để hiển thị trên UI hoặc tài liệu dự án.
namespace Contellation.Genaral.Licensing
{
    /// <summary>
    /// Thông tin mô tả siêu dữ liệu của một loại giấy phép phần mềm.
    /// </summary>
    public sealed class LicenseMetadata
    {
        /// <summary>Loại giấy phép.</summary>
        public LicenseType LicenseType { get; }

        /// <summary>Mã định danh chuẩn SPDX (ví dụ <c>MIT</c>, <c>Apache-2.0</c>, <c>LicenseRef-Proprietary</c>).</summary>
        public string SpdxId { get; }

        /// <summary>Tên hiển thị đầy đủ của giấy phép.</summary>
        public string DisplayName { get; }

        /// <summary>Tóm tắt ngắn bằng tiếng Việt về quyền và nghĩa vụ chính.</summary>
        public string SummaryVi { get; }

        /// <summary>Cho phép sử dụng vào mục đích thương mại hay không.</summary>
        public bool AllowsCommercialUse { get; }

        /// <summary>Có bắt buộc công khai mã nguồn khi phân phối bản chỉnh sửa hay không.</summary>
        public bool RequiresSourceDisclosure { get; }

        /// <summary>Khởi tạo siêu dữ liệu giấy phép.</summary>
        public LicenseMetadata(
            LicenseType licenseType,
            string spdxId,
            string displayName,
            string summaryVi,
            bool allowsCommercialUse,
            bool requiresSourceDisclosure)
        {
            LicenseType = licenseType;
            SpdxId = spdxId;
            DisplayName = displayName;
            SummaryVi = summaryVi;
            AllowsCommercialUse = allowsCommercialUse;
            RequiresSourceDisclosure = requiresSourceDisclosure;
        }
    }
}
