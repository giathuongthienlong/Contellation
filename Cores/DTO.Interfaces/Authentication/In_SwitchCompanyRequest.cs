// Thêm mới: Interface yêu cầu chuyển đổi công ty đang thao tác (trong phạm vi công ty được phép).
namespace DTO.Interfaces.Authentication
{
    public interface In_SwitchCompanyRequest
    {
        string CompanyId { get; set; }
    }
}
