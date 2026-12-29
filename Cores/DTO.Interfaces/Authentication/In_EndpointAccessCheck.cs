// Thêm mới: Interface kết quả kiểm tra quyền gọi Endpoint theo ma trận Menu - API (A7).
namespace DTO.Interfaces.Authentication
{
    public interface In_EndpointAccessCheck
    {
        bool IsAllowed { get; set; }
        string Reason { get; set; }
    }
}
