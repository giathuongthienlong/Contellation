// Thêm mới: Interface nền tảng đơn vị hành chính Việt Nam (Tỉnh/Huyện/Xã) tránh trùng lặp Id, Code, Name.
namespace DTO.Interfaces.HRM
{
    public interface In_VnAdminUnit
    {
        int Id { get; set; }
        string Code { get; set; }
        string Name { get; set; }
    }
}
