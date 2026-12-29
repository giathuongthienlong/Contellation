// Thêm mới: Giao diện lưu phiên đăng nhập JWT và ngữ cảnh đa công ty / phân hệ trong bộ nhớ cho WPF client.
using DTO.Authentication;
using DTO.Interfaces.Authentication;

namespace Systems.Interfaces
{
    /// <summary>
    /// Kho lưu trữ trạng thái xác thực hiện hành của người dùng trong bộ nhớ.
    /// </summary>
    public interface In_HrmSessionStore
    {
        /// <summary>Cho biết người dùng đã đăng nhập và còn AccessToken hợp lệ hay không.</summary>
        bool IsAuthenticated { get; }

        /// <summary>JWT AccessToken dùng cho tiêu đề Authorization Bearer.</summary>
        string AccessToken { get; }

        /// <summary>RefreshToken dùng để tự động cấp lại AccessToken khi gặp HTTP 401.</summary>
        string RefreshToken { get; }

        /// <summary>Thời điểm hết hạn AccessToken theo UTC.</summary>
        DateTime AccessTokenExpiresAtUtc { get; }

        /// <summary>Mã định danh người dùng.</summary>
        Guid UserId { get; }

        /// <summary>Tên đăng nhập hiện tại.</summary>
        string Username { get; }

        /// <summary>Email người dùng nếu có.</summary>
        string? Email { get; }

        /// <summary>Mã nhân viên gắn với tài khoản nếu có.</summary>
        string? EmployeeId { get; }

        /// <summary>Mã công ty đang làm việc (ActiveCompanyId).</summary>
        string ActiveCompanyId { get; }

        /// <summary>Mã phân hệ đang mở trên giao diện (HRM hoặc CRM).</summary>
        string ActiveModuleCode { get; set; }

        /// <summary>Danh sách công ty người dùng được phép xem dữ liệu.</summary>
        IReadOnlyList<In_Company> AccessibleCompanies { get; }

        /// <summary>Danh sách mã phân hệ tài khoản được cấp quyền (HRM, CRM...).</summary>
        IReadOnlyList<string> AllowedModules { get; }

        /// <summary>Danh sách vai trò hiệu lực của tài khoản.</summary>
        IReadOnlyList<In_UserEffectiveRole> Roles { get; }

        /// <summary>Danh sách mã quyền chi tiết.</summary>
        IReadOnlyList<string> Permissions { get; }

        /// <summary>Sự kiện phát ra mỗi khi phiên đăng nhập hoặc công ty đang chọn thay đổi.</summary>
        event EventHandler? SessionChanged;

        /// <summary>Cập nhật phiên từ phản hồi đăng nhập / làm mới / chuyển công ty.</summary>
        void ApplyLoginResponse(In_LoginResponse response, string? preferredModuleCode = null);

        /// <summary>Cập nhật danh sách công ty truy cập được từ API /me/companies.</summary>
        void UpdateAccessibleCompanies(string activeCompanyId, IReadOnlyList<En_Company> companies);

        /// <summary>Cập nhật danh sách phân hệ được cấp quyền từ API /me/modules.</summary>
        void UpdateAllowedModules(IReadOnlyList<En_AppModule> modules);

        /// <summary>Xóa sạch token và thông tin phiên khi đăng xuất.</summary>
        void Clear();
    }
}
