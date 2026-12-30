// Thêm mới: Thực thể Quận/Huyện kế thừa En_VnAdminUnit ánh xạ bảng [VnDistrict].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("VnDistrict", Schema = "dbo")]
    public sealed class En_VnDistrict : En_VnAdminUnit, In_VnDistrict
    {
        // Sửa: Ánh xạ đúng khóa Id của bảng địa giới hành chính.
        [SqlColumn("Id")]
        [SqlKey]
        public new int Id { get => base.Id; set => base.Id = value; }

        public int ProvinceId { get; set; }

        // Sửa: Ánh xạ đúng cột Code của bảng địa giới hành chính.
        [SqlColumn("Code")]
        public new string Code { get => base.Code; set => base.Code = value; }

        // Sửa: Ánh xạ đúng cột Name của bảng địa giới hành chính.
        [SqlColumn("Name")]
        public new string Name { get => base.Name; set => base.Name = value; }
    }
}
