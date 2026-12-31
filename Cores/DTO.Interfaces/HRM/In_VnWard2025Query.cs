// Thêm mới: Interface yêu cầu lấy Phường/Xã theo Tỉnh/Thành phố mới.
namespace DTO.Interfaces.HRM
{
    /// <summary>Yêu cầu lấy danh sách Phường/Xã/Đặc khu của một Tỉnh/Thành phố mới.</summary>
    public interface In_VnWard2025Query
    {
        /// <summary>Mã Tỉnh/Thành phố mới.</summary>
        int ProvinceId { get; set; }
    }
}
