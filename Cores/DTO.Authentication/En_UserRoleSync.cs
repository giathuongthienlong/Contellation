// Thêm mới: DTO yêu cầu đồng bộ SQL Server Role.
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    public sealed class En_UserRoleSync : In_UserRoleSync
    {
        [Required]
        public Guid UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string RoleId { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(ADD|DROP)$", ErrorMessage = "Action chỉ chấp nhận ADD hoặc DROP.")]
        public string Action { get; set; } = "ADD";
    }
}
