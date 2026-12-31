// Thêm mới: Tách hộp thoại chọn nơi lưu tệp khỏi ViewModel để có thể kiểm thử mà không mở giao diện.
namespace Systems.Interfaces
{
    /// <summary>Dịch vụ cho người dùng chọn vị trí và tên tệp khi xuất dữ liệu.</summary>
    public interface In_FileDialogService
    {
        /// <summary>Mở hộp thoại lưu tệp; trả về đường dẫn đã chọn hoặc null nếu người dùng hủy.</summary>
        /// <param name="defaultFileName">Tên tệp mặc định kèm phần mở rộng.</param>
        /// <param name="filter">Bộ lọc loại tệp theo cú pháp hộp thoại WPF.</param>
        /// <param name="defaultExtension">Phần mở rộng mặc định, ví dụ .csv.</param>
        /// <param name="title">Tiêu đề hộp thoại.</param>
        string? ShowSaveFileDialog(string defaultFileName, string filter, string defaultExtension, string title);
        // Thêm mới: Mở hộp thoại chọn tệp CSV/TXT xuất từ máy chấm công để nhập dữ liệu.
        string? ShowOpenFileDialog(string filter, string title);
    }
}
