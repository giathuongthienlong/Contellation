// Thêm mới: Thực thể tạo mới nhân sự kế thừa En_UpdateEmployeeRequest ánh xạ bảng [EmployeeInformation].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeInformation", Schema = "dbo")]
    public sealed class En_CreateEmployeeRequest : En_UpdateEmployeeRequest, In_CreateEmployeeRequest
    {
        [SqlKey]
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string Id { get; set; } = string.Empty;

        public DateTime? HireDate { get; set; }

        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
