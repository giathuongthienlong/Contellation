// Thêm mới: Interface truy vấn cây đa công ty và danh sách phân hệ (Module) được phép dùng khi đăng nhập.
using DTO.Authentication;

namespace DAL.Interfaces.UM
{
    public interface In_CompanyModuleRepository
    {
        Task<List<En_Company>> GetUserAccessibleCompaniesAsync(Guid userId, CancellationToken ct = default);
        Task<List<En_AppModule>> GetUserAllowedModulesAsync(Guid userId, string? companyId = null, CancellationToken ct = default);
        Task<bool> CheckUserModuleAccessAsync(Guid userId, string moduleCode, string? companyId = null, CancellationToken ct = default);
    }
}
