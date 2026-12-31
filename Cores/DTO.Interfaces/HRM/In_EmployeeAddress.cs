// Thêm mới: Interface chi tiết địa chỉ nhân sự kế thừa In_EmployeeAddressBase ánh xạ từ [vw_EmployeeAddressDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeAddress : In_EmployeeAddressBase
    {
        int AddressId { get; set; }
        string IdEmployee { get; set; }
        string AddressTypeName { get; set; }
        string WardName { get; set; }
        // Sửa: Giữ để tương thích với địa chỉ cũ; địa chỉ mới không có Quận/Huyện.
        [System.Obsolete("Địa chỉ từ 01/07/2025 không còn cấp Quận/Huyện.")]
        int DistrictId { get; set; }
        // Sửa: Giữ tên Quận/Huyện chỉ để hiển thị địa chỉ cũ.
        [System.Obsolete("Địa chỉ từ 01/07/2025 không còn cấp Quận/Huyện.")]
        string DistrictName { get; set; }
        int ProvinceId { get; set; }
        string ProvinceName { get; set; }
        string FullAddress { get; set; }
        // Thêm mới: Cung cấp Tỉnh/Thành phố mới và trạng thái địa chỉ cũ cho giao diện.
        /// <summary>Mã Tỉnh/Thành phố theo địa giới mới.</summary>
        int? Province2025Id { get; set; }
        /// <summary>Địa chỉ thuộc mô hình 3 cấp trước 01/07/2025.</summary>
        bool IsLegacy { get; set; }
    }
}
