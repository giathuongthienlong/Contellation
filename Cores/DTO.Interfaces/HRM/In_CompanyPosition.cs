// Thêm mới: Interface chức vụ ánh xạ bảng [CompanyPosition].
namespace DTO.Interfaces.HRM
{
    public interface In_CompanyPosition
    {
        string Id { get; set; }
        string DisplayName { get; set; }
        string? JobTitle { get; set; }
        byte HierarchyLevel { get; set; }
        string? ParentPositionId { get; set; }
    }
}
