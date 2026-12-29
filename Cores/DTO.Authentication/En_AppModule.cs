// Thêm mới: Thực thể Module hệ thống ánh xạ bảng [UserManagement].[dbo].[AppModule].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Authentication;

namespace DTO.Authentication
{
    [SqlTable("AppModule", Schema = "dbo")]
    public sealed class En_AppModule : In_AppModule
    {
        [SqlKey]
        public string Id { get; set; } = string.Empty;
        public string ModuleCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
