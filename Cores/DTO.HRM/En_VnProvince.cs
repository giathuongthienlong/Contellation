// Thêm mới: Thực thể Tỉnh/Thành phố kế thừa En_VnAdminUnit ánh xạ bảng [VnProvince].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("VnProvince", Schema = "dbo")]
    // Sửa: Cho phép En_VnProvince2025 kế thừa các thuộc tính Tỉnh/Thành phố thay vì khai báo lặp lại.
    public class En_VnProvince : En_VnAdminUnit, In_VnProvince
    {
        // Sửa: Ánh xạ đúng khóa Id của bảng địa giới hành chính.
        [SqlColumn("Id")]
        [SqlKey]
        public new int Id { get => base.Id; set => base.Id = value; }

        // Sửa: Ánh xạ đúng cột Code của bảng địa giới hành chính.
        [SqlColumn("Code")]
        public new string Code { get => base.Code; set => base.Code = value; }

        // Sửa: Ánh xạ đúng cột Name của bảng địa giới hành chính.
        [SqlColumn("Name")]
        public new string Name { get => base.Name; set => base.Name = value; }

        public string AdministrativeType { get; set; } = string.Empty;
    }
}
