// Thêm mới: Trạng thái tài sản công ty phục vụ quy trình cấp phát và thu hồi.
namespace DTO.Enums
{
    public enum E_AssetStatus
    {
        Available = 0,
        Assigned = 1,
        Maintenance = 2,
        Retired = 3
    }
}
