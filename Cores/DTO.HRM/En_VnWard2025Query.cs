// Thêm mới: Yêu cầu lấy Phường/Xã theo Tỉnh/Thành phố mới để API kiểm tra dữ liệu trước khi chuyển xuống BLL.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    /// <summary>Yêu cầu lấy danh sách Phường/Xã/Đặc khu của một Tỉnh/Thành phố mới.</summary>
    public class En_VnWard2025Query : In_VnWard2025Query
    {
        /// <summary>Mã Tỉnh/Thành phố mới.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "{0} phải là mã Tỉnh/Thành phố hợp lệ.")]
        [Display(Name = "Tỉnh/Thành phố")]
        public int ProvinceId { get; set; }
    }
}
