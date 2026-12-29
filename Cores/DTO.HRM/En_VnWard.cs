// Thêm mới: Thực thể Phường/Xã kế thừa En_VnAdminUnit ánh xạ bảng [VnWard].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("VnWard", Schema = "dbo")]
    public sealed class En_VnWard : En_VnAdminUnit, In_VnWard
    {
        [SqlColumn("WardId")]
        [SqlKey]
        public new int Id { get => base.Id; set => base.Id = value; }

        public int DistrictId { get; set; }

        [SqlColumn("WardCode")]
        public new string Code { get => base.Code; set => base.Code = value; }

        [SqlColumn("WardName")]
        public new string Name { get => base.Name; set => base.Name = value; }
    }
}
