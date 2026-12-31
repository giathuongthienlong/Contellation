// Thêm mới: Triển khai mở Dialog từ Contellation.Custom.Controls.Dialog cho 02.2 Hồ sơ chi tiết và 02.3 Lý lịch trích ngang.
using Contellation.Custom.Controls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Systems.Interfaces;

namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Dịch vụ hiển thị 02.2 Hồ sơ nhân sự và 02.3 Lý lịch trích ngang trong <see cref="Dialog"/> của Contellation.Custom.
    /// </summary>
    public sealed class HrmDialogService : In_HrmDialogService
    {
        /// <summary>Token vùng chứa Dialog đặt trên MainWindow.</summary>
        public const string DialogToken = "MainDialogHost";

        private Dialog? _activeDialog;

        /// <inheritdoc />
        public void ShowEmployeeDetail(In_EmployeeDetailViewModel viewModel)
        {
            ShowTemplateDialog(viewModel, "EmployeeDetailViewTemplate", width: 1120, maxHeight: 780);
        }

        /// <inheritdoc />
        public void ShowEmployeeResume(In_EmployeeResumeViewModel viewModel)
        {
            ShowTemplateDialog(viewModel, "EmployeeResumeViewTemplate", width: 1020, maxHeight: 780);
        }

        // Thêm mới: Mở hộp thoại theo DataTemplate bất kỳ cho các màn hình Operations 04.1–06.2.
        /// <inheritdoc />
        public void ShowDialog(object viewModel, string templateResourceKey, double width = 880, double maxHeight = 760)
        {
            ShowTemplateDialog(viewModel, templateResourceKey, width, maxHeight);
        }

        /// <inheritdoc />
        public void CloseActiveDialog()
        {
            if (_activeDialog is not null)
            {
                _activeDialog.Close();
                _activeDialog = null;
            }
            Dialog.Close(DialogToken);
        }

        private void ShowTemplateDialog(object viewModel, string templateResourceKey, double width, double maxHeight)
        {
            CloseActiveDialog();

            DataTemplate? template = Application.Current?.TryFindResource(templateResourceKey) as DataTemplate;
            var contentControl = new ContentControl
            {
                Content = viewModel,
                ContentTemplate = template
            };

            // Tính kích thước linh hoạt theo cửa sổ hiện tại để không bị tràn màn hình nhỏ nhưng vẫn cuộn mượt.
            System.Windows.Window? mainWin = Application.Current?.MainWindow;
            double effectiveWidth = mainWin is not null && mainWin.ActualWidth > 200
                ? Math.Min(width, mainWin.ActualWidth - 96)
                : width;
            double effectiveHeight = mainWin is not null && mainWin.ActualHeight > 200
                ? Math.Min(maxHeight, mainWin.ActualHeight - 88)
                : maxHeight;

            var card = new Border
            {
                Width = Math.Max(760, effectiveWidth),
                Height = Math.Max(520, effectiveHeight),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Child = contentControl
            };
            card.SetResourceReference(Border.BackgroundProperty, "C_WindowBackgroundBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "C_SeparatorBrush");

            _activeDialog = Dialog.Show(card, DialogToken);
            Dialog.SetMaskCanClose(_activeDialog, true);
        }
    }
}
