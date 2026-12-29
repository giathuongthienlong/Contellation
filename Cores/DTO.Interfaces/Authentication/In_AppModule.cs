// Thêm mới: Interface mô tả một phân hệ Shared Project (HRM, CRM...) mà tài khoản/công ty được phép dùng.
namespace DTO.Interfaces.Authentication
{
    public interface In_AppModule
    {
        string Id { get; set; }
        string ModuleCode { get; set; }
        string DisplayName { get; set; }
        string? Description { get; set; }
        bool IsActive { get; set; }
    }
}
