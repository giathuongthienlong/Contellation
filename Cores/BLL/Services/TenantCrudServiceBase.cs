// Thêm mới: Lớp BLL nền tảng đa công ty áp dụng ClassValidator, ép CompanyId từ JWT Principal và tích hợp In_CacheService.
using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces.Access;
using DTO.HRM;
using DTO.Interfaces.Base;

namespace BLL.Services
{
    public abstract class TenantCrudServiceBase<TInterface, TKey> : In_TenantCrudService<TInterface, TKey>
        where TInterface : In_TenantEntity<TKey>
    {
        protected readonly In_TenantRepository<TInterface, TKey> _repo;
        protected readonly In_CacheService _cache;
        protected abstract string CacheScope { get; }

        protected TenantCrudServiceBase(In_TenantRepository<TInterface, TKey> repo, In_CacheService cache)
        {
            _repo = repo;
            _cache = cache;
        }

        public Task<In_PagedResult<TInterface>> GetPagedAsync(HrmJwtPrincipal principal, SqlQueryFilter? filter = null, CancellationToken ct = default)
        {
            filter ??= new SqlQueryFilter();
            IReadOnlyCollection<string> scope = ResolveAllowedCompanies(principal);
            string cacheKey = _cache.BuildTenantKey(scope, CacheScope, $"p:{filter.PageIndex}:{filter.PageSize}:{filter.SearchKeyword}:{filter.OrderBy}:{filter.OrderDescending}:{filter.UseView}");
            return _cache.GetOrCreateAsync(cacheKey, () => _repo.GetPagedAsync(filter, scope, ct), TimeSpan.FromSeconds(45));
        }

        public Task<TInterface?> GetByIdAsync(HrmJwtPrincipal principal, TKey id, bool useView = false, CancellationToken ct = default)
        {
            IReadOnlyCollection<string> scope = ResolveAllowedCompanies(principal);
            string cacheKey = _cache.BuildTenantKey(scope, CacheScope, $"id:{id}:{useView}");
            return _cache.GetOrCreateAsync(cacheKey, () => _repo.GetByIdAsync(id, scope, useView, ct), TimeSpan.FromSeconds(60));
        }

        public async Task<int> CreateAsync(HrmJwtPrincipal principal, TInterface entity, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(entity);
            // Bảo mật: luôn ép CompanyId từ ActiveCompanyId trong token đã xác thực, không tin payload client gửi lên.
            entity.CompanyId = principal.ActiveCompanyId;
            entity.CreateTime = DateTime.Now;
            entity.IsDeleted = false;
            int rows = await _repo.InsertAsync(entity, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return rows;
        }

        public async Task<TKey?> CreateAndGetIdAsync(HrmJwtPrincipal principal, TInterface entity, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(entity);
            entity.CompanyId = principal.ActiveCompanyId;
            entity.CreateTime = DateTime.Now;
            entity.IsDeleted = false;
            TKey? id = await _repo.InsertAndGetIdentityAsync(entity, ct).ConfigureAwait(false);
            _cache.RemoveByPrefix(CacheScope);
            return id;
        }

        public async Task<int> UpdateAsync(HrmJwtPrincipal principal, TInterface entity, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(entity);
            // Sửa: Kiểm tra bản ghi hiện tại theo phạm vi đọc rồi chặn ghi (403) nếu thuộc công ty con; chỉ ghi trong phạm vi WriteCompanyIds.
            TInterface? existing = await _repo.GetByIdAsync(entity.Id, ResolveAllowedCompanies(principal), useView: false, ct).ConfigureAwait(false);
            if (existing is null)
                throw new HrmBusinessException("Không tìm thấy bản ghi hoặc không thuộc phạm vi công ty được phép.", 404, "NOT_FOUND_OR_FORBIDDEN");
            HrmTenantGuard.EnsureWritable(existing.CompanyId, "Không tìm thấy bản ghi hoặc không thuộc phạm vi công ty được phép.");

            entity.CompanyId = existing.CompanyId;
            entity.UpdateTime = DateTime.Now;
            entity.UpdateBy = principal.EmployeeId ?? principal.Username;
            int rows = await _repo.UpdateAsync(entity, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            if (rows == 0)
                throw new HrmBusinessException("Không tìm thấy bản ghi hoặc không thuộc phạm vi công ty được phép.", 404, "NOT_FOUND_OR_FORBIDDEN");
            _cache.RemoveByPrefix(CacheScope);
            return rows;
        }

        public async Task<int> DeleteAsync(HrmJwtPrincipal principal, TKey id, CancellationToken ct = default)
        {
            // Sửa: Kiểm tra bản ghi hiện tại theo phạm vi đọc rồi chặn xóa (403) nếu thuộc công ty con; chỉ xóa trong phạm vi WriteCompanyIds.
            TInterface? existing = await _repo.GetByIdAsync(id, ResolveAllowedCompanies(principal), useView: false, ct).ConfigureAwait(false);
            if (existing is null)
                throw new HrmBusinessException("Không tìm thấy bản ghi hoặc không thuộc phạm vi công ty được phép.", 404, "NOT_FOUND_OR_FORBIDDEN");
            HrmTenantGuard.EnsureWritable(existing.CompanyId, "Không tìm thấy bản ghi hoặc không thuộc phạm vi công ty được phép.");

            int rows = await _repo.SoftDeleteAsync(id, principal.EmployeeId ?? principal.Username, ResolveWriteCompanies(principal), ct).ConfigureAwait(false);
            if (rows == 0)
                throw new HrmBusinessException("Không tìm thấy bản ghi hoặc không thuộc phạm vi công ty được phép.", 404, "NOT_FOUND_OR_FORBIDDEN");
            _cache.RemoveByPrefix(CacheScope);
            return rows;
        }

        /// <summary>Trả phạm vi công ty được phép ghi (chỉ công ty đang làm việc của phiên hiện tại).</summary>
        protected static IReadOnlyCollection<string> ResolveWriteCompanies(HrmJwtPrincipal principal)
        {
            // Thêm mới: Tách rõ phạm vi ghi chỉ gồm ActiveCompanyId để công ty mẹ không thể sửa/xóa dữ liệu công ty con.
            SqlTenantScope? tenantScope = SqlTenantScopeAccessor.Current;
            if (tenantScope is not null)
                return tenantScope.WriteCompanyIds;
            return string.IsNullOrWhiteSpace(principal.ActiveCompanyId)
                ? Array.Empty<string>()
                : new[] { principal.ActiveCompanyId };
        }

        protected static IReadOnlyCollection<string> ResolveAllowedCompanies(HrmJwtPrincipal principal)
        {
            // Sửa: Trong request API dùng phạm vi đọc đã tính theo công ty đang làm việc (mặc định chỉ cmp, hoặc gồm công ty con khi yêu cầu rõ ràng),
            // để không còn trả toàn bộ cmps và để khóa cache tách theo đúng phạm vi công ty.
            SqlTenantScope? tenantScope = SqlTenantScopeAccessor.Current;
            if (tenantScope is not null)
                return tenantScope.ReadCompanyIds;
            if (principal.AllowedCompanyIds is { Count: > 0 })
                return principal.AllowedCompanyIds;
            return string.IsNullOrWhiteSpace(principal.ActiveCompanyId)
                ? Array.Empty<string>()
                : new[] { principal.ActiveCompanyId };
        }
    }
}
