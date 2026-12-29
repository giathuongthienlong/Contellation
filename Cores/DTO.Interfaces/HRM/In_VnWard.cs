// Thêm mới: Interface Phường/Xã kế thừa In_VnAdminUnit.
namespace DTO.Interfaces.HRM
{
    public interface In_VnWard : In_VnAdminUnit
    {
        int DistrictId { get; set; }
    }
}
