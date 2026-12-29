// Thêm mới: Interface chi tiết địa chỉ nhân sự kế thừa In_EmployeeAddressBase ánh xạ từ [vw_EmployeeAddressDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeAddress : In_EmployeeAddressBase
    {
        int AddressId { get; set; }
        string IdEmployee { get; set; }
        string AddressTypeName { get; set; }
        string WardName { get; set; }
        int DistrictId { get; set; }
        string DistrictName { get; set; }
        int ProvinceId { get; set; }
        string ProvinceName { get; set; }
        string FullAddress { get; set; }
    }
}
