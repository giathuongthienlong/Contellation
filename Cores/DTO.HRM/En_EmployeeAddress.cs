// Thêm mới: Thực thể chi tiết địa chỉ nhân sự kế thừa En_CreateEmployeeAddressRequest ánh xạ [vw_EmployeeAddressDetail].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("EmployeeAddress", Schema = "dbo", ViewName = "vw_EmployeeAddressDetail")]
    public sealed class En_EmployeeAddress : En_CreateEmployeeAddressRequest, In_EmployeeAddress
    {
        [SqlKey]
        [SqlIdentity]
        public int AddressId { get; set; }

        public string IdEmployee { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("AddressTypeName", ReadOnly = true, ViewOnly = true)]
        public string AddressTypeName { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("WardName", ReadOnly = true, ViewOnly = true)]
        public string WardName { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        // Sửa: Giữ để tương thích với địa chỉ cũ; địa chỉ 2 cấp không còn Quận/Huyện.
        [System.Obsolete("Địa chỉ từ 01/07/2025 không còn cấp Quận/Huyện.")]
        [SqlColumn("DistrictId", ReadOnly = true, ViewOnly = true)]
        public int DistrictId { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        // Sửa: Giữ tên Quận/Huyện chỉ để hiển thị địa chỉ cũ.
        [System.Obsolete("Địa chỉ từ 01/07/2025 không còn cấp Quận/Huyện.")]
        [SqlColumn("DistrictName", ReadOnly = true, ViewOnly = true)]
        public string DistrictName { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("ProvinceId", ReadOnly = true, ViewOnly = true)]
        public int ProvinceId { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("ProvinceName", ReadOnly = true, ViewOnly = true)]
        public string ProvinceName { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("FullAddress", ReadOnly = true, ViewOnly = true)]
        public string FullAddress { get; set; } = string.Empty;
    
        // Thêm mới: Trả Tỉnh/Thành phố mới mà không thay đổi ý nghĩa ProvinceId cũ.
        /// <summary>Mã Tỉnh/Thành phố theo địa giới mới; NULL với địa chỉ cũ.</summary>
        [SqlColumn("Province2025Id", ReadOnly = true, ViewOnly = true)]
        public int? Province2025Id { get; set; }

        // Thêm mới: Cho giao diện biết địa chỉ đang hiển thị theo địa giới cũ.
        /// <summary>Địa chỉ thuộc mô hình 3 cấp trước 01/07/2025.</summary>
        [SqlColumn("IsLegacy", ReadOnly = true, ViewOnly = true)]
        public bool IsLegacy { get; set; }

        // Thêm mới: CompanyId của nhân viên/hội thoại cha, chỉ có trên View, dùng để lọc theo phạm vi công ty; không ghi xuống bảng gốc.
        [SqlTenantColumn]
        [SqlColumn("CompanyId", ReadOnly = true, ViewOnly = true)]
        public string CompanyId { get; set; } = string.Empty;

    }
}
