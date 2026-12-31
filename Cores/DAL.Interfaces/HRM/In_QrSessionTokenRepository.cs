// Thêm mới: Interface Repository quản lý phiên QR đăng nhập Desktop và QR chấm công xoay vòng.
using DAL.Interfaces.Access;
using DTO.Interfaces.HRM;

namespace DAL.Interfaces.HRM
{
    public interface In_QrSessionTokenRepository : In_TenantRepository<In_QrSessionToken, string>
    {
        Task<In_QrSessionToken?> GetByTokenAsync(string token, CancellationToken ct = default);
        Task InsertTokenAsync(In_QrSessionToken entity, CancellationToken ct = default);
        Task UpdateTokenAsync(In_QrSessionToken entity, CancellationToken ct = default);
    }
}
