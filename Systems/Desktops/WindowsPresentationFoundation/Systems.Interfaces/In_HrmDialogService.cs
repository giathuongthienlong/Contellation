// Thêm mới: Dịch vụ mở và đóng hộp thoại (Dialog) của Contellation.Custom cho màn hình 02.2 Hồ sơ chi tiết và 02.3 Lý lịch trích ngang.
namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng mở hộp thoại nổi bằng <c>Contellation.Custom.Controls.Dialog</c> cho các màn hình chi tiết nhân sự.
    /// </summary>
    public interface In_HrmDialogService
    {
        /// <summary>Mở hộp thoại 02.2 Hồ sơ nhân sự chi tiết (thêm mới hoặc xem/sửa).</summary>
        void ShowEmployeeDetail(In_EmployeeDetailViewModel viewModel);

        /// <summary>Mở hộp thoại 02.3 Lý lịch trích ngang.</summary>
        void ShowEmployeeResume(In_EmployeeResumeViewModel viewModel);

        /// <summary>Đóng hộp thoại HRM đang mở (nếu có).</summary>
        void CloseActiveDialog();
    }
}
