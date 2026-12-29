// Thêm mới: Interface Tỉnh/Thành phố kế thừa In_VnAdminUnit.
namespace DTO.Interfaces.HRM
{
    public interface In_VnProvince : In_VnAdminUnit
    {
        string AdministrativeType { get; set; }
    }
}
