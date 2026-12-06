using Contellation.Custom.Enums;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Extensions;
using Contellation.Custom.Interops;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Nút của Contellation: nhiều kiểu <see cref="Appearance"/>, biểu tượng qua <see cref="Element.Icon"/>,
    /// và nút thanh tiêu đề (Đóng, Thu nhỏ, Phóng to, Khôi phục, Trợ giúp).
    /// </summary>
    /// <remarks>
    /// Trong XAML dùng tiền tố <c>ui:</c> để không nhầm với <see cref="System.Windows.Controls.Button"/>.
    /// Biểu tượng: <c>ui:Element.Icon="fa:FloppyDisk"</c>. Hướng dẫn dùng: <c>Buttons/Normal/ReadMe.md</c>.
    /// Style ngầm định đặt <see cref="Appearance"/> thành <see cref="ControlAppearance.Secondary"/>,
    /// dù mặc định của thuộc tính phụ thuộc là <see cref="ControlAppearance.Primary"/>.
    /// </remarks>
    public class Button : System.Windows.Controls.Button
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="Button"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static Button()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Button), new FrameworkPropertyMetadata(typeof(Button)));
        }

        #region Appearance & General Properties

        /// <summary>
        /// Kiểu màu của nút: Primary, Secondary, Info, Dark, Light, Danger, Success, Caution, Transparent.
        /// </summary>
        /// <remarks>Mặc định của thuộc tính là <see cref="ControlAppearance.Primary"/>; style mặc định gán Secondary.</remarks>
        public ControlAppearance Appearance
        {
            get { return (ControlAppearance)GetValue(AppearanceProperty); }
            set { SetValue(AppearanceProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Appearance"/>.</summary>
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.Register(nameof(Appearance),
            typeof(ControlAppearance), typeof(Button), new PropertyMetadata(ControlAppearance.Primary));

        /// <summary>Nền khi rê chuột lên nút.</summary>
        /// <remarks>Mặc định theo metadata nền của <see cref="Border"/>. Style theo <see cref="Appearance"/> thường ghi đè.</remarks>
        public Brush? MouseOverBackground
        {
            get { return (Brush?)GetValue(MouseOverBackgroundProperty); }
            set { SetValue(MouseOverBackgroundProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="MouseOverBackground"/>.</summary>
        public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.Register(nameof(MouseOverBackground), typeof(Brush),
            typeof(Button), new PropertyMetadata(Border.BackgroundProperty.DefaultMetadata.DefaultValue));

        /// <summary>Màu viền khi rê chuột lên nút.</summary>
        public Brush? MouseOverBorderBrush
        {
            get { return (Brush?)GetValue(MouseOverBorderBrushProperty); }
            set { SetValue(MouseOverBorderBrushProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="MouseOverBorderBrush"/>.</summary>
        public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.Register(nameof(MouseOverBorderBrush), typeof(Brush),
            typeof(Button), new PropertyMetadata(Border.BorderBrushProperty.DefaultMetadata.DefaultValue));

        /// <summary>Nền dùng cho nhóm nút (kế thừa xuống cây visual, phục vụ thanh tiêu đề).</summary>
        /// <remarks>Mặc định <see cref="SystemColors.ControlBrush"/>.</remarks>
        public Brush ButtonsBackground
        {
            get => (Brush)GetValue(ButtonsBackgroundProperty);
            set => SetValue(ButtonsBackgroundProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ButtonsBackground"/>.</summary>
        public static readonly DependencyProperty ButtonsBackgroundProperty = DependencyProperty.Register(
            nameof(ButtonsBackground),
            typeof(Brush),
            typeof(Button),
            new FrameworkPropertyMetadata(SystemColors.ControlBrush, FrameworkPropertyMetadataOptions.Inherits)
        );

        /// <summary>Màu chữ khi nhấn nút.</summary>
        /// <remarks>Mặc định <see cref="SystemColors.ControlTextBrush"/>, kế thừa xuống cây visual.</remarks>
        public Brush? PressedForeground
        {
            get { return (Brush?)GetValue(PressedForegroundProperty); }
            set { SetValue(PressedForegroundProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PressedForeground"/>.</summary>
        public static readonly DependencyProperty PressedForegroundProperty = DependencyProperty.Register(nameof(PressedForeground), typeof(Brush),
            typeof(Button), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Nền khi nhấn nút.</summary>
        public Brush? PressedBackground
        {
            get { return (Brush?)GetValue(PressedBackgroundProperty); }
            set { SetValue(PressedBackgroundProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PressedBackground"/>.</summary>
        public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.Register(nameof(PressedBackground), typeof(Brush),
            typeof(Button), new PropertyMetadata(Border.BackgroundProperty.DefaultMetadata.DefaultValue));

        /// <summary>Màu viền khi nhấn nút.</summary>
        public Brush? PressedBorderBrush
        {
            get { return (Brush?)GetValue(PressedBorderBrushProperty); }
            set { SetValue(PressedBorderBrushProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PressedBorderBrush"/>.</summary>
        public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.Register(nameof(PressedBorderBrush), typeof(Brush),
            typeof(Button), new PropertyMetadata(Border.BorderBrushProperty.DefaultMetadata.DefaultValue));

        /// <summary>Bán kính bo góc của nút.</summary>
        /// <remarks>Mặc định <c>0,0,0,0</c>. Style thường gán theo khoá <c>ControlCornerRadius</c> / <c>DefaultCornerRadius</c>.</remarks>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CornerRadius"/>.</summary>
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius),
            typeof(Button), new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        #endregion

        #region TitleBar Support Properties
        /// <summary>
        /// Vai trò của nút trên thanh tiêu đề: Unknown, Minimize, Maximize, Restore, Close, Help, Other.
        /// </summary>
        /// <remarks>
        /// Mặc định <see cref="ButtonAction.Unknown"/>. Khi khác Unknown, template tự gán biểu tượng Kind
        /// (<c>fa:WindowMinimize</c>, <c>fa:WindowMaximize</c>, <c>fa:WindowRestore</c>, <c>fa:Xmark</c>, <c>fa:CircleQuestion</c>),
        /// kích thước và lệnh <see cref="TitleBar.TemplateButtonCommand"/>.
        /// Trường thuộc tính phụ thuộc tên là <see cref="ActionButtonProperty"/> (giữ nguyên tên cũ).
        /// </remarks>
        public ButtonAction TypeAction
        {
            get { return (ButtonAction)GetValue(ActionButtonProperty); }
            set { SetValue(ActionButtonProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="TypeAction"/>.</summary>
        public static readonly DependencyProperty ActionButtonProperty = DependencyProperty.Register(nameof(TypeAction), typeof(ButtonAction),
            typeof(Button), new PropertyMetadata(ButtonAction.Unknown, OnButtonTypeChanged));

        private static void OnButtonTypeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Button titleBarButton) { return; }

            titleBarButton.OnButtonTypeChanged(e);
        }
        /// <summary>Cập nhật mã hit-test HWND tương ứng với <see cref="TypeAction"/> mới.</summary>
        /// <param name="e">Tham số thay đổi; <c>NewValue</c> là <see cref="ButtonAction"/>.</param>
        protected void OnButtonTypeChanged(DependencyPropertyChangedEventArgs e)
        {
            var buttonType = (ButtonAction)e.NewValue;

            _returnValue = buttonType switch
            {
                ButtonAction.Unknown => User32.WM_NCHITTEST.HTNOWHERE,

                ButtonAction.Other => User32.WM_NCHITTEST.HTCLIENT,
                ButtonAction.Help => User32.WM_NCHITTEST.HTHELP,
                ButtonAction.Close => User32.WM_NCHITTEST.HTCLIENT,

                ButtonAction.Minimize => User32.WM_NCHITTEST.HTMINBUTTON,
                ButtonAction.Restore => User32.WM_NCHITTEST.HTMAXBUTTON,
                ButtonAction.Maximize => User32.WM_NCHITTEST.HTMAXBUTTON,
                _ => throw new ArgumentOutOfRangeException("e.NewValue", buttonType, $"Unsupported button type: {buttonType}.")
            };

        }

        /// <summary>Màu chữ/biểu tượng của nút thanh tiêu đề khi không rê chuột.</summary>
        /// <remarks>Mặc định <see cref="SystemColors.ControlTextBrush"/>, kế thừa xuống cây visual.</remarks>
        public Brush? ButtonsForeground
        {
            get { return (Brush?)GetValue(ButtonsForegroundProperty); }
            set { SetValue(ButtonsForegroundProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ButtonsForeground"/>.</summary>
        public static readonly DependencyProperty ButtonsForegroundProperty = DependencyProperty.Register(nameof(ButtonsForeground), typeof(Brush),
            typeof(Button), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Màu chữ/biểu tượng của nút thanh tiêu đề khi rê chuột.</summary>
        /// <remarks>Mặc định <see langword="null"/>. Template tiêu đề gán <c>ControlForegroundSecondary</c>.</remarks>
        public Brush? MouseOverButtonsForeground
        {
            get { return (Brush?)GetValue(MouseOverButtonsForegroundProperty); }
            set { SetValue(MouseOverButtonsForegroundProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="MouseOverButtonsForeground"/>.</summary>
        public static readonly DependencyProperty MouseOverButtonsForegroundProperty = DependencyProperty.Register(nameof(MouseOverButtonsForeground), typeof(Brush),
                typeof(Button), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>
        /// Màu chữ đang dùng để vẽ nút thanh tiêu đề (chuyển giữa <see cref="ButtonsForeground"/> và
        /// <see cref="MouseOverButtonsForeground"/> khi rê chuột).
        /// </summary>
        public Brush? RenderButtonsForeground
        {
            get { return (Brush?)GetValue(RenderButtonsForegroundProperty); }
            set { SetValue(RenderButtonsForegroundProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="RenderButtonsForeground"/>.</summary>
        public static readonly DependencyProperty RenderButtonsForegroundProperty = DependencyProperty.Register(nameof(RenderButtonsForeground), typeof(Brush),
            typeof(Button), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits));

        #endregion

        #region Internal Fields & Logic
        /// <summary>Cho biết nút đang ở trạng thái rê chuột (cập nhật từ <see cref="Hover"/> / hook HWND).</summary>
        public bool IsHovered { get; private set; }
        private readonly Brush _defaultBackgroundBrush = Brushes.Transparent; // REVIEW: Should it be transparent?
        private User32.WM_NCHITTEST _returnValue;

        private bool _isClickedDown;
        #endregion

        /// <summary>Khởi tạo nút và theo dõi thay đổi <see cref="ButtonsForeground"/> khi đã nạp.</summary>
        public Button()
        {
            Loaded += Button_Loaded;
            Unloaded += Button_Unloaded;
        }

        private void Button_Unloaded(object sender, RoutedEventArgs e)
        {
            DependencyPropertyDescriptor.FromProperty(ButtonsForegroundProperty, typeof(Brush)).RemoveValueChanged(this, OnButtonsForegroundChanged);
        }

        private void Button_Loaded(object sender, RoutedEventArgs e)
        {
            SetCurrentValue(RenderButtonsForegroundProperty, ButtonsForeground);
            DependencyPropertyDescriptor.FromProperty(ButtonsForegroundProperty, typeof(Brush)).AddValueChanged(this, OnButtonsForegroundChanged);
        }

        private void OnButtonsForegroundChanged(object? sender, EventArgs e)
        {
            SetCurrentValue(RenderButtonsForegroundProperty, IsHovered ? MouseOverButtonsForeground : ButtonsForeground);
        }

        /// <summary>Chuyển nút sang trạng thái rê chuột (nền và màu chữ tương ứng).</summary>
        public void Hover()
        {
            if (IsHovered) { return; }

            SetCurrentValue(BackgroundProperty, MouseOverBackground);
            if (MouseOverButtonsForeground != null) { SetCurrentValue(RenderButtonsForegroundProperty, MouseOverButtonsForeground); }
            IsHovered = true;

        }

        /// <summary>Gỡ trạng thái rê chuột, trả nền và màu chữ về ban đầu.</summary>
        public void RemoveHover()
        {
            if (!IsHovered) { return; }

            SetCurrentValue(BackgroundProperty, _defaultBackgroundBrush);
            SetCurrentValue(RenderButtonsForegroundProperty, ButtonsForeground);

            IsHovered = false;
            _isClickedDown = false;
        }

        /// <summary>
        /// Nhấn nút từ mã (dùng khi hook HWND của thanh tiêu đề nhận nhả chuột): phát <c>Click</c> VÀ thực thi
        /// <see cref="System.Windows.Controls.Primitives.ButtonBase.Command"/>.
        /// </summary>
        /// <remarks>
        /// Chỉ <c>RaiseEvent(ClickEvent)</c> thì Command không chạy (Command được thực thi trong <c>OnClick</c>),
        /// nên các nút Thu nhỏ / Phóng to / Trợ giúp (hit-test HTMINBUTTON / HTMAXBUTTON / HTHELP, chuột đi qua WM_NCLBUTTON*)
        /// sẽ không làm gì cả. Gọi <c>OnClick()</c> để chạy đúng như một cú nhấp chuột thường.
        /// </remarks>
        public void InvokeClick()
        {
            _isClickedDown = false;

            if (!IsEnabled) { return; }

            OnClick();
        }

        /// <summary>Xử lý thông điệp HWND cho nút trên thanh tiêu đề (hit-test, rê chuột, nhấn).</summary>
        /// <param name="msg">Thông điệp cửa sổ.</param>
        /// <param name="lParam">Tham số thông điệp (tọa độ chuột).</param>
        /// <param name="returnIntPtr">Mã trả về cho hit-test khi xử lý xong.</param>
        /// <returns><see langword="true"/> nếu thông điệp đã được xử lý.</returns>
        internal bool ReactToHwndHook(User32.WM msg, IntPtr lParam, out IntPtr returnIntPtr)
        {
            returnIntPtr = IntPtr.Zero;

            switch (msg)
            {
                case User32.WM.NCHITTEST:
                    if (this.IsMouseOverElement(lParam))
                    {
                        /*Debug.WriteLine($"Hitting {ButtonType} | return code {_returnValue}");*/
                        Hover();
                        returnIntPtr = (IntPtr)_returnValue;
                        return true;
                    }

                    RemoveHover();
                    return false;
                case User32.WM.NCMOUSELEAVE: /* Mouse leaves the window */
                    RemoveHover();
                    return false;
                case User32.WM.NCLBUTTONDOWN when this.IsMouseOverElement(lParam): /* Left button clicked down */
                    _isClickedDown = true;
                    return true;
                case User32.WM.NCLBUTTONUP when _isClickedDown && this.IsMouseOverElement(lParam): /* Left button clicked up */
                    InvokeClick();
                    return true;
                default:
                    return false;
            }
        }

    }
}
