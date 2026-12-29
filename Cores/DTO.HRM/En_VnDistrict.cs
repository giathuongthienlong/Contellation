// Thêm mới: Thực thể Quận/Huyện kế thừa En_VnAdminUnit ánh xạ bảng [VnDistrict].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("VnDistrict", Schema = "dbo")]
    public sealed class En_VnDistrict : En_VnAdminUnit, In_VnDistrict
    {
        [SqlColumn("DistrictId")]
        [SqlKey]
        public new int Id { get => base.Id; set => base.Id = value; }

        public int ProvinceId { get; set; }

        [SqlColumn("DistrictCode")]
        public new string Code { get => base.Code; set => base.Code = value; }

        [SqlColumn("DistrictName")]
        public new string Name { get => base.Name; set => base.Name = value; }
    }
}
