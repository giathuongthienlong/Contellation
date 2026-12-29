// Thêm mới: DTO tạo tài khoản người dùng mới kèm phạm vi công ty mặc định.
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.Authentication
{
    public sealed class En_CreateUserRequest : In_CreateUserRequest
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống.")]
        [StringLength(100, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(150)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Mật khẩu không được để trống.")]
        [StringLength(128, MinimumLength = 8)]
        public string Password { get; set; } = string.Empty;

        [StringLength(50)]
        public string? EmployeeId { get; set; }

        [Required]
        [StringLength(50)]
        public string RoleId { get; set; } = "ROL_EMP";

        [StringLength(50)]
        public string? DepartmentScopeId { get; set; }

        [StringLength(50)]
        public string? CompanyId { get; set; }

        [StringLength(30)]
        public string AccessScope { get; set; } = "Self";
            public string? SqlLoginName { get; set; }
        public string? SqlDatabaseUserName { get; set; }
    }
}
