// Thêm mới: Lớp kết quả phân trang triển khai In_PagedResult<T>.
using DTO.Interfaces.Base;

namespace DTO.Response
{
    public sealed class En_PagedResult<T> : In_PagedResult<T>
    {
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalCount { get; set; }
        public List<T> Items { get; set; } = new();
    }
}
