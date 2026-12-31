// Thêm mới: DTO yêu cầu tạo phiên QR đăng nhập Desktop.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_QrLoginCreateRequest : In_QrLoginCreateRequest
    {
        [StringLength(50)]
        public string? RequestedCompanyId { get; set; }

        [StringLength(200)]
        public string? ClientInfo { get; set; }
    }
}
