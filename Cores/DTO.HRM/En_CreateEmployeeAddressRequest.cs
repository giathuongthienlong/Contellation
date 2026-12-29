// Thêm mới: Thực thể tạo địa chỉ nhân sự (lớp nền cho En_EmployeeAddress).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeAddress", Schema = "dbo")]
    public class En_CreateEmployeeAddressRequest : In_EmployeeAddressBase
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [RegularExpression("^(Permanent|Temporary|Current|Hometown)$", ErrorMessage = "{0} phải là Permanent/Temporary/Current/Hometown.")]
        [Display(Name = "Loại địa chỉ")]
        public string AddressType { get; set; } = "Current";

        [Range(1, int.MaxValue, ErrorMessage = "{0} phải là mã Phường/Xã hợp lệ.")]
        [Display(Name = "Phường/Xã")]
        public int WardId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(250)]
        [Display(Name = "Số nhà / Tên đường")]
        public string StreetAddress { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }
    }
}
