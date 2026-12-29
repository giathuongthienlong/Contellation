// Thêm mới: Interface nền tảng địa chỉ nhân sự theo cấp hành chính Việt Nam.
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeAddressBase
    {
        string AddressType { get; set; }
        int WardId { get; set; }
        string StreetAddress { get; set; }
        bool IsPrimary { get; set; }
    }
}
