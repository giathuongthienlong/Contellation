// Thêm mới: Interface Quận/Huyện kế thừa In_VnAdminUnit.
namespace DTO.Interfaces.HRM
{
    public interface In_VnDistrict : In_VnAdminUnit
    {
        int ProvinceId { get; set; }
    }
}
