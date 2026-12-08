using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Nút có mũi tên xổ xuống: bấm để mở <see cref="ContextMenu"/> gán vào <see cref="Flyout"/>, ngay dưới nút.
    /// Kế thừa toàn bộ giao diện của <see cref="Button"/> (Appearance, <c>ui:Element.Icon</c>...).
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;ui:DropDownButton Content="Xuất file" ui:Element.Icon="fa:FileExport"&gt;
    ///     &lt;ui:DropDownButton.Flyout&gt;
    ///         &lt;ContextMenu&gt;
    ///             &lt;MenuItem Header="Excel" Command="{Binding ExportExcelCommand}" /&gt;
    ///             &lt;MenuItem Header="PDF" Command="{Binding ExportPdfCommand}" /&gt;
    ///         &lt;/ContextMenu&gt;
    ///     &lt;/ui:DropDownButton.Flyout&gt;
    /// &lt;/ui:DropDownButton&gt;
    /// </code>
    /// </example>
    public class DropDownButton : Button
    {
        private ContextMenu? _contextMenu;
        private long _closedAtTick;

        /// <summary>Dùng style mặc định riêng của <see cref="DropDownButton"/>.</summary>
        static DropDownButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DropDownButton), new FrameworkPropertyMetadata(typeof(DropDownButton)));
        }

        /// <summary>
        /// Menu xổ xuống. Hỗ trợ <see cref="ContextMenu"/> (khuyến nghị). DataContext của menu được kế thừa từ nút.
        /// </summary>
        public object? Flyout
        {
            get { return GetValue(FlyoutProperty); }
            set { SetValue(FlyoutProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Flyout"/>.</summary>
        public static readonly DependencyProperty FlyoutProperty = DependencyProperty.Register(nameof(Flyout), typeof(object),
            typeof(DropDownButton), new PropertyMetadata(null, OnFlyoutChanged));

        /// <summary>
        /// Biểu tượng mũi tên ở cuối nút (Kind của Contellation.Icons). Mặc định <c>fa:ChevronDown</c>; đặt <c>{x:Null}</c> để ẩn.
        /// </summary>
        public object? DropDownIcon
        {
            get { return GetValue(DropDownIconProperty); }
            set { SetValue(DropDownIconProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="DropDownIcon"/>.</summary>
        public static readonly DependencyProperty DropDownIconProperty = DependencyProperty.Register(nameof(DropDownIcon), typeof(object),
            typeof(DropDownButton), new PropertyMetadata("fa:ChevronDown"));

        /// <summary>
        /// Menu đang mở hay không. Hai chiều: đặt <see langword="true"/> để mở menu bằng code/binding.
        /// </summary>
        public bool IsDropDownOpen
        {
            get { return (bool)GetValue(IsDropDownOpenProperty); }
            set { SetValue(IsDropDownOpenProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsDropDownOpen"/>.</summary>
        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool),
            typeof(DropDownButton), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDropDownOpenChanged));

        private static void OnFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DropDownButton dropDownButton) { dropDownButton.OnFlyoutChanged(e.NewValue); }
        }

        private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DropDownButton dropDownButton) { dropDownButton.OnIsDropDownOpenChanged((bool)e.NewValue); }
        }

        /// <summary>Gọi khi <see cref="Flyout"/> đổi: gỡ sự kiện của menu cũ, gắn vào menu mới.</summary>
        /// <param name="value">Giá trị mới của <see cref="Flyout"/>.</param>
        protected virtual void OnFlyoutChanged(object? value)
        {
            if (_contextMenu is not null)
            {
                _contextMenu.Opened -= OnContextMenuOpened;
                _contextMenu.Closed -= OnContextMenuClosed;
                _contextMenu = null;
            }

            if (value is ContextMenu contextMenu)
            {
                _contextMenu = contextMenu;
                _contextMenu.Opened += OnContextMenuOpened;
                _contextMenu.Closed += OnContextMenuClosed;
            }
        }

        /// <summary>Menu đóng: đặt <see cref="IsDropDownOpen"/> = <see langword="false"/>.</summary>
        protected virtual void OnContextMenuClosed(object sender, RoutedEventArgs e)
        {
            _closedAtTick = Environment.TickCount64;
            SetCurrentValue(IsDropDownOpenProperty, false);
        }

        /// <summary>Menu mở: đặt <see cref="IsDropDownOpen"/> = <see langword="true"/>.</summary>
        protected virtual void OnContextMenuOpened(object sender, RoutedEventArgs e)
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
        }

        /// <summary>Mở/đóng menu theo <see cref="IsDropDownOpen"/>.</summary>
        /// <param name="isOpen">Giá trị mới.</param>
        protected virtual void OnIsDropDownOpenChanged(bool isOpen)
        {
            if (_contextMenu is null || _contextMenu.IsOpen == isOpen) { return; }

            if (isOpen)
            {
                if (_contextMenu.DataContext is null) { _contextMenu.SetCurrentValue(DataContextProperty, DataContext); }
                _contextMenu.SetCurrentValue(MinWidthProperty, ActualWidth);
                _contextMenu.SetCurrentValue(ContextMenu.PlacementTargetProperty, this);
                _contextMenu.SetCurrentValue(ContextMenu.PlacementProperty, PlacementMode.Bottom);
            }

            _contextMenu.SetCurrentValue(ContextMenu.IsOpenProperty, isOpen);
        }

        /// <summary>Bấm nút: chạy Command (nếu có) rồi bật/tắt menu.</summary>
        protected override void OnClick()
        {
            base.OnClick();

            if (_contextMenu is null) { return; }

            // Bấm vào nút khi menu đang mở: menu tự đóng ở MouseDown, không mở lại ngay ở Click.
            if (!_contextMenu.IsOpen && Environment.TickCount64 - _closedAtTick < 250) { return; }

            SetCurrentValue(IsDropDownOpenProperty, !_contextMenu.IsOpen);
        }
    }
}
