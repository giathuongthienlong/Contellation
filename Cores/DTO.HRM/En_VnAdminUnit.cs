// Thêm mới: Lớp nền đơn vị hành chính Việt Nam (Tỉnh/Huyện/Xã) tránh trùng lặp thuộc tính.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    public abstract class En_VnAdminUnit : In_VnAdminUnit
    {
        [SqlKey]
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
