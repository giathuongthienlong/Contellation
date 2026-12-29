// Thêm mới: Interface chuẩn cho kết quả phân trang dùng chung giữa API, BLL và Client.
namespace DTO.Interfaces.Base
{
    public interface In_PagedResult<T>
    {
        int PageIndex { get; set; }
        int PageSize { get; set; }
        int TotalCount { get; set; }
        List<T> Items { get; set; }
    }
}
