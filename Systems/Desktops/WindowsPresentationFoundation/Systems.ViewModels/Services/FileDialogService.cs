// Thêm mới: Dùng hộp thoại lưu tệp có sẵn của WPF để người dùng tự chọn nơi lưu tệp xuất.
using Microsoft.Win32;
using System.Windows;
using Systems.Interfaces;

namespace Systems.ViewModels.Services
{
    /// <summary>Dịch vụ hiển thị hộp thoại lưu tệp của Windows.</summary>
    public sealed class FileDialogService : In_FileDialogService
    {
        /// <inheritdoc />
        public string? ShowSaveFileDialog(string defaultFileName, string filter, string defaultExtension, string title)
        {
            var dialog = new SaveFileDialog
            {
                Title = title,
                FileName = defaultFileName,
                Filter = filter,
                DefaultExt = defaultExtension,
                AddExtension = true,
                CheckPathExists = true,
                OverwritePrompt = true
            };
            Window? owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
                ?? Application.Current?.MainWindow;
            bool? result = owner is not null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            return result == true ? dialog.FileName : null;
        }

        // Thêm mới: Mở hộp thoại OpenFileDialog của WPF để chọn tệp chấm công CSV/TXT.
        public string? ShowOpenFileDialog(string filter, string title)
        {
            var dialog = new OpenFileDialog
            {
                Title = title,
                Filter = filter,
                CheckFileExists = true,
                Multiselect = false
            };
            Window? owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
                ?? Application.Current?.MainWindow;
            bool? result = owner is not null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            return result == true ? dialog.FileName : null;
        }
    }
}
