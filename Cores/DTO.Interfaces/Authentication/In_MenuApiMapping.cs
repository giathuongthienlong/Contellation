// Thêm mới: Interface ánh xạ Menu <-> API Endpoint (A7).
namespace DTO.Interfaces.Authentication
{
    public interface In_MenuApiMapping
    {
        int Id { get; set; }
        string MenuId { get; set; }
        string EndpointId { get; set; }
        string AccessAction { get; set; }
        DateTime CreateTime { get; set; }
    }
}
