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

        [SqlColumn("AddressTypeName", ReadOnly = true)]
        public string AddressTypeName { get; set; } = string.Empty;

        [SqlColumn("WardName", ReadOnly = true)]
        public string WardName { get; set; } = string.Empty;

        [SqlColumn("DistrictId", ReadOnly = true)]
        public int DistrictId { get; set; }

        [SqlColumn("DistrictName", ReadOnly = true)]
        public string DistrictName { get; set; } = string.Empty;

        [SqlColumn("ProvinceId", ReadOnly = true)]
        public int ProvinceId { get; set; }

        [SqlColumn("ProvinceName", ReadOnly = true)]
        public string ProvinceName { get; set; } = string.Empty;

        [SqlColumn("FullAddress", ReadOnly = true)]
        public string FullAddress { get; set; } = string.Empty;
    }
}
