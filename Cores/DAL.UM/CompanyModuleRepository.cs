// Thêm mới: Cài đặt truy vấn đa công ty & phân quyền module qua Stored Procedure tự sinh của In_SqlExecute.
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.UM;
using DTO.Authentication;

namespace DAL.UM
{
    public sealed class CompanyModuleRepository : In_CompanyModuleRepository
    {
        private readonly In_HrmDbContext _db;

        public CompanyModuleRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<En_Company>> GetUserAccessibleCompaniesAsync(Guid userId, CancellationToken ct = default)
            => _db.UserManagementDb.ExecuteStoredProcedureAsync<En_Company>(
                "sp_GetUserAccessibleCompanies",
                new { UserId = userId },
                ct: ct);

        public Task<List<En_AppModule>> GetUserAllowedModulesAsync(Guid userId, string? companyId = null, CancellationToken ct = default)
            => _db.UserManagementDb.ExecuteStoredProcedureAsync<En_AppModule>(
                "sp_GetUserAllowedModules",
                new { UserId = userId, CompanyId = companyId },
                ct: ct);

        public Task<bool> CheckUserModuleAccessAsync(Guid userId, string moduleCode, string? companyId = null, CancellationToken ct = default)
            => _db.UserManagementDb.ExecuteStoredProcedureScalarAsync<bool>(
                "sp_CheckUserModuleAccess",
                new { UserId = userId, ModuleCode = moduleCode, CompanyId = companyId },
                ct: ct);
    }
}
