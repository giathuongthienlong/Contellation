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

        // Sửa: Giữ thuộc tính WardId cũ để tương thích; cho phép NULL vì địa chỉ mới chỉ trỏ tới Ward2025Id.
        /// <summary>Mã Phường/Xã theo địa giới cũ trước 01/07/2025.</summary>
        [System.Obsolete("Dùng Ward2025Id cho địa chỉ theo mô hình 2 cấp từ 01/07/2025.")]
        [Range(0, int.MaxValue, ErrorMessage = "{0} phải là mã Phường/Xã hợp lệ.")]
        [Display(Name = "Phường/Xã")]
        public int? WardId { get; set; }

        // Thêm mới: Lưu tham chiếu tới Phường/Xã/Đặc khu mới.
        /// <summary>Mã Phường/Xã/Đặc khu theo địa giới từ 01/07/2025.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "{0} phải là mã Phường/Xã hợp lệ.")]
        [Display(Name = "Phường/Xã")]
        public int? Ward2025Id { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(250)]
        [Display(Name = "Số nhà / Tên đường")]
        public string StreetAddress { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }
    }
}
