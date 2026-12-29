// Thêm mới: Interface BLL chuẩn cho mọi phân hệ đa công ty (tự kiểm tra hợp lệ, gán CompanyId từ token, cache tìm kiếm & hủy cache khi ghi).
using Contellation.General.Interfaces.Server;
using DTO.HRM;
using DTO.Interfaces.Base;

namespace BLL.Interfaces.HRM
{
    public interface In_TenantCrudService<TInterface, TKey>
    {
        Task<In_PagedResult<TInterface>> GetPagedAsync(HrmJwtPrincipal principal, SqlQueryFilter? filter = null, CancellationToken ct = default);
        Task<TInterface?> GetByIdAsync(HrmJwtPrincipal principal, TKey id, bool useView = false, CancellationToken ct = default);
        Task<int> CreateAsync(HrmJwtPrincipal principal, TInterface entity, CancellationToken ct = default);
        Task<TKey?> CreateAndGetIdAsync(HrmJwtPrincipal principal, TInterface entity, CancellationToken ct = default);
        Task<int> UpdateAsync(HrmJwtPrincipal principal, TInterface entity, CancellationToken ct = default);
        Task<int> DeleteAsync(HrmJwtPrincipal principal, TKey id, CancellationToken ct = default);
    }
}
