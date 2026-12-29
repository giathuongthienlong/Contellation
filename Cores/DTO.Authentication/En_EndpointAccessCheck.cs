// Thêm mới: Thực thể kết quả kiểm tra quyền gọi API Endpoint (A7).
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    public sealed class En_EndpointAccessCheck : In_EndpointAccessCheck
    {
        public bool IsAllowed { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
