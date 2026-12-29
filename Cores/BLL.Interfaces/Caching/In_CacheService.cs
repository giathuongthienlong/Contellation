// Thêm mới: Interface dịch vụ bộ nhớ đệm (Cache) cô lập theo công ty (Multi-Company) giúp tăng tốc tìm kiếm & truy vấn lặp.
namespace BLL.Interfaces.Caching
{
    public interface In_CacheService
    {
        /// <summary>Tạo khóa cache chuẩn gắn tiền tố công ty và phạm vi để dữ liệu các công ty không bao giờ trộn lẫn.</summary>
        string BuildTenantKey(IReadOnlyCollection<string> companyIds, string scope, string suffix);

        /// <summary>Lấy giá trị từ cache hoặc gọi factory nạp dữ liệu và lưu lại theo TTL.</summary>
        Task<T> GetOrCreateAsync<T>(string key, Func<Task<T>> factory, TimeSpan? ttl = null);

        /// <summary>Xóa một khóa cache cụ thể.</summary>
        void Remove(string key);

        /// <summary>Xóa toàn bộ khóa cache có cùng tiền tố (dùng để hủy cache ngay khi có thao tác ghi/sửa/xóa).</summary>
        void RemoveByPrefix(string prefix);
    }
}
