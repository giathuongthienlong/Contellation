// Thêm mới: Interface nền tảng địa chỉ nhân sự theo cấp hành chính Việt Nam.
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeAddressBase
    {
        string AddressType { get; set; }
        // Sửa: Giữ thuộc tính cũ để đọc địa chỉ 3 cấp và hỗ trợ client cũ; địa chỉ mới dùng Ward2025Id.
        /// <summary>Mã Phường/Xã theo địa giới cũ trước 01/07/2025.</summary>
        [System.Obsolete("Dùng Ward2025Id cho địa chỉ theo mô hình 2 cấp từ 01/07/2025.")]
        int? WardId { get; set; }
        // Thêm mới: Tham chiếu Phường/Xã/Đặc khu theo mô hình 2 cấp.
        /// <summary>Mã Phường/Xã/Đặc khu theo địa giới từ 01/07/2025.</summary>
        int? Ward2025Id { get; set; }
        string StreetAddress { get; set; }
        bool IsPrimary { get; set; }
    }
}
