// Thêm mới: DTO yêu cầu xác nhận phiên QR đăng nhập từ Mobile.
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class En_QrApproveRequest : In_QrApproveRequest
    {
        [Required]
        [StringLength(128)]
        public string Token { get; set; } = string.Empty;

        [StringLength(50)]
        public string? CompanyId { get; set; }
    }
}
