// Thêm mới: Repository quản lý phiên QR đăng nhập Desktop và QR chấm công xoay vòng dùng In_SqlExecute.
using Contellation.Genaral.Heplers;
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class QrSessionTokenRepository : TenantRepositoryBase<In_QrSessionToken, En_QrSessionToken, string>, In_QrSessionTokenRepository
    {
        public QrSessionTokenRepository(In_HrmDbContext db) : base(db) { }

        public Task<In_QrSessionToken?> GetByTokenAsync(string token, CancellationToken ct = default)
            => Sql.SelectByIdAsync<In_QrSessionToken, En_QrSessionToken>(token, useView: false, ct: ct);

        public Task InsertTokenAsync(In_QrSessionToken entity, CancellationToken ct = default)
        {
            En_QrSessionToken concrete = entity is En_QrSessionToken c ? c : ObjectMapper.MapObjectToClass<En_QrSessionToken>(entity);
            return Sql.InsertAsync(concrete, ct);
        }

        public Task UpdateTokenAsync(In_QrSessionToken entity, CancellationToken ct = default)
        {
            En_QrSessionToken concrete = entity is En_QrSessionToken c ? c : ObjectMapper.MapObjectToClass<En_QrSessionToken>(entity);
            return Sql.UpdateAsync(concrete, ct: ct);
        }
    }
}
