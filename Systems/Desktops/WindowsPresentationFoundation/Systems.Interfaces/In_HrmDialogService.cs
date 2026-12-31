// Thay đổi: Mở rộng dịch vụ Dialog dùng chung cho các hộp thoại tạo mới/chi tiết của 8 màn hình Operations (04.1–06.2).
namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng mở hộp thoại nổi bằng <c>Contellation.Custom.Controls.Dialog</c> cho các màn hình HRM.
    /// </summary>
    public interface In_HrmDialogService
    {
        /// <summary>Mở hộp thoại 02.2 Hồ sơ nhân sự chi tiết (thêm mới hoặc xem/sửa).</summary>
        void ShowEmployeeDetail(In_EmployeeDetailViewModel viewModel);

        /// <summary>Mở hộp thoại 02.3 Lý lịch trích ngang.</summary>
        void ShowEmployeeResume(In_EmployeeResumeViewModel viewModel);

        // Thêm mới: Mở hộp thoại bất kỳ theo khóa DataTemplate cho các màn hình Operations 04.1–06.2.
        /// <summary>Mở hộp thoại Contellation.Custom theo tên DataTemplate tài nguyên.</summary>
        void ShowDialog(object viewModel, string templateResourceKey, double width = 880, double maxHeight = 760);

        /// <summary>Đóng hộp thoại HRM đang mở (nếu có).</summary>
        void CloseActiveDialog();
    }
}
