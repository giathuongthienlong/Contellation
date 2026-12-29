// Thêm mới: Thực thể Tỉnh/Thành phố kế thừa En_VnAdminUnit ánh xạ bảng [VnProvince].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("VnProvince", Schema = "dbo")]
    public sealed class En_VnProvince : En_VnAdminUnit, In_VnProvince
    {
        [SqlColumn("ProvinceId")]
        [SqlKey]
        public new int Id { get => base.Id; set => base.Id = value; }

        [SqlColumn("ProvinceCode")]
        public new string Code { get => base.Code; set => base.Code = value; }

        [SqlColumn("ProvinceName")]
        public new string Name { get => base.Name; set => base.Name = value; }

        public string AdministrativeType { get; set; } = string.Empty;
    }
}
