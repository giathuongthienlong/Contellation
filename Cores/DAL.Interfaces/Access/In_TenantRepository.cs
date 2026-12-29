// Thêm mới: Interface Repository đa công ty dùng bộ tự sinh truy vấn SQL (không tự ghép chuỗi SQL trong từng Repository).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Base;

namespace DAL.Interfaces.Access
{
    public interface In_TenantRepository<TInterface, TKey>
    {
        Task<In_PagedResult<TInterface>> GetPagedAsync(SqlQueryFilter filter, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default);
        Task<TInterface?> GetByIdAsync(TKey id, IReadOnlyCollection<string> allowedCompanyIds, bool useView = false, CancellationToken ct = default);
        Task<int> InsertAsync(TInterface entity, CancellationToken ct = default);
        Task<TKey?> InsertAndGetIdentityAsync(TInterface entity, CancellationToken ct = default);
        Task<int> UpdateAsync(TInterface entity, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default);
        Task<int> SoftDeleteAsync(TKey id, string? updatedBy, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default);
    }
}
