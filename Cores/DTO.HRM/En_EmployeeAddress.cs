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

        [SqlColumn("DistrictId", ReadOnly = true, ViewOnly = true)]
        public int DistrictId { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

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
    
        // Thêm mới: CompanyId của nhân viên/hội thoại cha, chỉ có trên View, dùng để lọc theo phạm vi công ty; không ghi xuống bảng gốc.
        [SqlTenantColumn]
        [SqlColumn("CompanyId", ReadOnly = true, ViewOnly = true)]
        public string CompanyId { get; set; } = string.Empty;

    }
}
