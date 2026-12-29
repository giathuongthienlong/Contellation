// Thêm mới: Thực thể ánh xạ Menu <-> API Endpoint ánh xạ bảng [MenuApiMapping] (A7).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    [SqlTable("MenuApiMapping", Schema = "dbo")]
    public sealed class En_MenuApiMapping : In_MenuApiMapping
    {
        [SqlKey]
        [SqlIdentity]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string MenuId { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string EndpointId { get; set; } = string.Empty;

        [RegularExpression("^(Read|Create|Update|Delete|Approve)$")]
        public string AccessAction { get; set; } = "Read";

        public DateTime CreateTime { get; set; } = DateTime.Now;
    }
}
