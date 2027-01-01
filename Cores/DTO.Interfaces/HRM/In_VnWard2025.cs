// Thêm mới: Interface Phường/Xã/Đặc khu trực thuộc Tỉnh/Thành phố từ 01/07/2025.
namespace DTO.Interfaces.HRM
{
    /// <summary>Phường, xã hoặc đặc khu theo địa giới hành chính từ 01/07/2025.</summary>
    public interface In_VnWard2025 : In_VnAdminUnit
    {
        /// <summary>Mã Tỉnh/Thành phố mới chứa đơn vị này.</summary>
        int ProvinceId { get; set; }
    }
}
