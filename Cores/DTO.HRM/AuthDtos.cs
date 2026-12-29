// Thêm mới: Các DTO xác thực, phiên đăng nhập, phân quyền và đồng bộ vai trò SQL Server cho CSDL [UserManagement].
using DTO.Configs;
using DTO.Interfaces.Authentication;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    /// <summary>Yêu cầu đăng nhập HRM API.</summary>
    public sealed class LoginRequestDto : En_BaseAccess, In_Login
    {
        //[Required(ErrorMessage = "{0} không được để trống.")]
        //[StringLength(150, MinimumLength = 3, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        //[Display(Name = "Tên đăng nhập hoặc Email")]
        //public string UsernameOrEmail { get; set; } = string.Empty;

        //[Required(ErrorMessage = "{0} không được để trống.")]
        //[StringLength(128, MinimumLength = 6, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        //[Display(Name = "Mật khẩu")]
        //public string Password { get; set; } = string.Empty;

        [StringLength(200)]
        public string? DeviceInfo { get; set; }
    }

    /// <summary>Phản hồi đăng nhập thành công gồm JWT, Refresh Token, vai trò SQL Server và quyền hiệu lực.</summary>
    public sealed class LoginResponseDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? EmployeeId { get; set; }
        public bool MustChangePassword { get; set; }
        public string AccessToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiresAtUtc { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAtUtc { get; set; }
        public List<UserEffectiveRoleDto> Roles { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }

    /// <summary>Thông tin vai trò người dùng ánh xạ với SQL Server Database Role từ [vw_UserEffectiveSqlRoles].</summary>
    public sealed class UserEffectiveRoleDto
    {
        public string RoleId { get; set; } = string.Empty;
        public string RoleCode { get; set; } = string.Empty;
        public string RoleDisplayName { get; set; } = string.Empty;
        public byte ManagementLevel { get; set; }
        public string ScopeType { get; set; } = "Self";
        public string? DepartmentScopeId { get; set; }
        public string SqlRoleName { get; set; } = string.Empty;
        public bool IsMemberInSqlServer { get; set; }
    }

    /// <summary>Yêu cầu làm mới Access Token hoặc đăng xuất phiên.</summary>
    public sealed class RefreshTokenRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [Display(Name = "Refresh Token")]
        public string RefreshToken { get; set; } = string.Empty;
    }

    /// <summary>Kết quả kiểm tra quyền từ thủ tục [sp_CheckUserPermission].</summary>
    public sealed class UserPermissionCheckDto
    {
        public bool IsAllowed { get; set; }
        public string DecisionSource { get; set; } = string.Empty;
        public byte ManagementLevel { get; set; }
        public string ScopeType { get; set; } = "Self";
    }

    /// <summary>Yêu cầu đồng bộ thành viên vào/ra SQL Server Database Role qua [sp_SyncUserToSqlRole].</summary>
    public sealed class UserRoleSyncDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [Display(Name = "Mã tài khoản")]
        public Guid UserId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(20)]
        [Display(Name = "Mã vai trò")]
        public string RoleId { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [RegularExpression("^(ADD|REMOVE)$", ErrorMessage = "{0} chỉ chấp nhận ADD hoặc REMOVE.")]
        [Display(Name = "Hành động đồng bộ")]
        public string Action { get; set; } = "ADD";
    }

    /// <summary>Yêu cầu tạo tài khoản mới liên kết 1-1 với nhân sự HRM.</summary>
    public sealed class CreateUserRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(64, MinimumLength = 3, ErrorMessage = "{0} phải từ {2} đến {1} ký tự.")]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "{0} không đúng định dạng email.")]
        [StringLength(150)]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(128, MinimumLength = 6, ErrorMessage = "{0} phải tối thiểu {2} ký tự.")]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = string.Empty;

        [StringLength(12)]
        [Display(Name = "Mã nhân viên HRM")]
        public string? EmployeeId { get; set; }

        [StringLength(20)]
        public string RoleId { get; set; } = "ROL_EMP";

        [StringLength(10)]
        public string? DepartmentScopeId { get; set; }

        [StringLength(128)]
        public string? SqlLoginName { get; set; }

        [StringLength(128)]
        public string? SqlDatabaseUserName { get; set; }
    }

    /// <summary>Dữ liệu xác thực mật khẩu đọc từ [Users] phục vụ kiểm tra PBKDF2 ở tầng BLL.</summary>
    public sealed class UserCredentialRecordDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
        public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();
        public int PasswordIterations { get; set; } = 100000;
    }
}
