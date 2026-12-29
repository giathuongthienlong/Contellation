// Thêm mới: Lớp Repository nền tảng đa công ty gọi 100% API tự sinh truy vấn của In_SqlExecute và tự động khóa phạm vi CompanyId.
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DTO.Interfaces.Base;
using DTO.Response;

namespace DAL.AccessWrappers
{
    public abstract class TenantRepositoryBase<TInterface, TClass, TKey> : In_TenantRepository<TInterface, TKey>
        where TClass : class, TInterface, new()
    {
        protected readonly In_HrmDbContext _db;

        protected TenantRepositoryBase(In_HrmDbContext db)
        {
            _db = db;
        }

        /// <summary>Trả kết nối SQL đích (mặc định là CSDL HRM; lớp con có thể ghi đè cho CSDL khác).</summary>
        protected virtual In_SqlExecute Sql => _db.HrmDb;

        public async Task<In_PagedResult<TInterface>> GetPagedAsync(
            SqlQueryFilter filter,
            IReadOnlyCollection<string> allowedCompanyIds,
            CancellationToken ct = default)
        {
            filter ??= new SqlQueryFilter();
            // Bắt buộc gán danh sách CompanyId được phép từ JWT Principal để bộ sinh truy vấn tự lọc WHERE [CompanyId] IN (...).
            filter.AllowedCompanyIds = allowedCompanyIds;
            if (filter.PageIndex <= 0) filter.PageIndex = 1;
            if (filter.PageSize <= 0) filter.PageSize = 20;

            int total = await Sql.CountAsync<TClass>(filter, ct).ConfigureAwait(false);
            List<TInterface> items = await Sql.SelectAsync<TInterface, TClass>(filter, ct).ConfigureAwait(false);

            return new En_PagedResult<TInterface>
            {
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize,
                TotalCount = total,
                Items = items
            };
        }

        public Task<TInterface?> GetByIdAsync(TKey id, IReadOnlyCollection<string> allowedCompanyIds, bool useView = false, CancellationToken ct = default)
            => Sql.SelectByIdAsync<TInterface, TClass>(id!, allowedCompanyIds, useView, ct);

        public Task<int> InsertAsync(TInterface entity, CancellationToken ct = default)
        {
            TClass concrete = entity is TClass c ? c : ObjectMapper.MapObjectToClass<TClass>(entity);
            return Sql.InsertAsync(concrete, ct);
        }

        public Task<TKey?> InsertAndGetIdentityAsync(TInterface entity, CancellationToken ct = default)
        {
            TClass concrete = entity is TClass c ? c : ObjectMapper.MapObjectToClass<TClass>(entity);
            return Sql.InsertAndGetIdentityAsync<TClass, TKey>(concrete, ct);
        }

        public Task<int> UpdateAsync(TInterface entity, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default)
        {
            TClass concrete = entity is TClass c ? c : ObjectMapper.MapObjectToClass<TClass>(entity);
            return Sql.UpdateAsync(concrete, allowedCompanyIds, ct);
        }

        public Task<int> SoftDeleteAsync(TKey id, string? updatedBy, IReadOnlyCollection<string> allowedCompanyIds, CancellationToken ct = default)
            => Sql.SoftDeleteAsync<TClass>(id!, updatedBy, allowedCompanyIds, ct);
    }
}
