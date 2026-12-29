// Thêm mới: DTO yêu cầu chuyển đổi công ty đang thao tác (map từ object qua ObjectMapper).
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    public sealed class En_SwitchCompanyRequest : In_SwitchCompanyRequest
    {
        [Required(ErrorMessage = "Mã công ty không được để trống.")]
        [StringLength(50)]
        public string CompanyId { get; set; } = string.Empty;
    }
}
