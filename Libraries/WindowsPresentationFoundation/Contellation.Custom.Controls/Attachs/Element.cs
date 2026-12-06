using Contellation.Custom.Enums.Control.Placements;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Tập thuộc tính gắn dùng chung cho các ô nhập và nút
    /// (chữ gợi ý, biểu tượng, góc bo, đồng bộ mục đã chọn của DataGrid, ...).
    /// </summary>
    /// <remarks>
    /// Trong XAML hãy viết <c>ui:Element.TênThuộcTính="..."</c> trực tiếp trên control đích
    /// (ví dụ <c>ui:TextBox</c>, <c>ui:Button</c>, <c>ui:NumberBox</c>). Không cần tạo sẵn một thể hiện
    /// <see cref="Element"/>. Các wrapper trên chính lớp này chỉ có tác dụng khi tự tạo đối tượng
    /// <see cref="Element"/>; với control khác hãy dùng Get/Set hoặc cú pháp thuộc tính gắn.
    /// Hướng dẫn dùng: <c>Attachs/ReadMe.md</c>. Thư viện biểu tượng: <c>Libraries/Icons/ReadMe.md</c>.
    /// </remarks>
    public class Element : DependencyObject
    {
        #region
        /// <summary>
        /// Chữ gợi ý khi ô nhập trống. Trong XAML: <c>ui:Element.Placeholder="Nhập họ và tên..."</c>.
        /// </summary>
        /// <remarks>Mặc định <see langword="null"/>. Thuộc tính gắn, kế thừa xuống cây visual.</remarks>
        public string? Placeholder
        {
            get => (string?)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Placeholder"/>.</summary>
        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.RegisterAttached(nameof(Placeholder),
            typeof(string), typeof(Element),
            new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Gán <see cref="Placeholder"/> lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value">Chuỗi gợi ý; <see langword="null"/> hoặc rỗng nếu không dùng chữ gợi ý.</param>
        public static void SetPlaceholder(DependencyObject element, string? value) => element.SetValue(PlaceholderProperty, value);

        /// <summary>Lấy <see cref="Placeholder"/> đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns>Chuỗi gợi ý, hoặc <see langword="null"/> nếu chưa gán.</returns>
        public static string? GetPlaceholder(DependencyObject element) => (string?)element.GetValue(PlaceholderProperty);

        /// <summary>
        /// Bật hiện chữ gợi ý <see cref="Placeholder"/>. Trong XAML: <c>ui:Element.PlaceholderEnabled="True"</c>.
        /// </summary>
        /// <remarks>
        /// Mặc định <see langword="false"/>. Template của TextBox/NumberBox ẩn ô gợi ý khi giá trị này là
        /// <see langword="false"/>, nên cần gán <c>True</c> (kèm <see cref="Placeholder"/>) thì chữ gợi ý mới hiện.
        /// </remarks>
        public bool PlaceholderEnabled
        {
            get => (bool)GetValue(PlaceholderEnabledProperty);
            set => SetValue(PlaceholderEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PlaceholderEnabled"/>.</summary>
        public static readonly DependencyProperty PlaceholderEnabledProperty = DependencyProperty.RegisterAttached(nameof(PlaceholderEnabled),
            typeof(bool), typeof(Element), new PropertyMetadata(false));

        /// <summary>Gán <see cref="PlaceholderEnabled"/> lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value"><see langword="true"/> để hiện chữ gợi ý; mặc định <see langword="false"/>.</param>
        public static void SetPlaceholderEnabled(DependencyObject element, bool value) => element.SetValue(PlaceholderEnabledProperty, value);

        /// <summary>Lấy <see cref="PlaceholderEnabled"/> đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns><see langword="true"/> nếu chữ gợi ý được bật.</returns>
        public static bool GetPlaceholderEnabled(DependencyObject element) => (bool)element.GetValue(PlaceholderEnabledProperty);

        #endregion

        /// <summary>
        /// Vị trí biểu tượng <see cref="Icon"/> trong ô nhập: trái hoặc phải.
        /// Trong XAML: <c>ui:Element.IconPlacement="Left"</c> hoặc <c>Right</c>.
        /// </summary>
        /// <remarks>Mặc định <see cref="HorizontalPlacement.Left"/>.</remarks>
        public HorizontalPlacement IconPlacement
        {
            get => (HorizontalPlacement)GetValue(IconPlacementProperty);
            set => SetValue(IconPlacementProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IconPlacement"/>.</summary>
        public static readonly DependencyProperty IconPlacementProperty = DependencyProperty.RegisterAttached(nameof(IconPlacement),
            typeof(HorizontalPlacement), typeof(Element), new FrameworkPropertyMetadata(HorizontalPlacement.Left));

        /// <summary>Gán <see cref="IconPlacement"/> lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value"><see cref="HorizontalPlacement.Left"/> hoặc <see cref="HorizontalPlacement.Right"/>.</param>
        public static void SetIconPlacement(DependencyObject element, HorizontalPlacement value) => element.SetValue(IconPlacementProperty, value);

        /// <summary>Lấy <see cref="IconPlacement"/> đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns>Vị trí biểu tượng; mặc định <see cref="HorizontalPlacement.Left"/>.</returns>
        public static HorizontalPlacement GetIconPlacement(DependencyObject element) => (HorizontalPlacement)element.GetValue(IconPlacementProperty);

        /// <summary>
        /// Biểu tượng gắn lên control. Trong XAML: <c>ui:Element.Icon="fa:User"</c>.
        /// </summary>
        /// <remarks>
        /// Nên dùng chuỗi Kind của Contellation.Icons (ví dụ <c>fa:Star</c>, <c>mdi:Account</c>, <c>fluent:Home24</c>),
        /// enum (<c>FontAwesomeIcon</c>, <c>MaterialDesignIcon</c>, <c>FluentRegularIcon</c>, <c>FluentFilledIcon</c>)
        /// hoặc <c>IconGlyph</c>. Mặc định <see langword="null"/> (không vẽ biểu tượng).
        /// Cách cũ (ký tự glyph + <see cref="FontFamilyIcon"/>) vẫn dùng được với các template còn
        /// <c>ContentPresenter</c> (NumberBox, PasswordBox, CalendarDatePicker).
        /// Template của TextBox và Button đã chuyển sang <c>icons:Icon</c> và chỉ hiểu Kind/enum/<c>IconGlyph</c>.
        /// </remarks>
        public object? Icon
        {
            get => GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Icon"/>.</summary>
        public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(nameof(Icon),
            typeof(object), typeof(Element), new PropertyMetadata(null));

        /// <summary>Gán <see cref="Icon"/> lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value">Chuỗi Kind, enum, <c>IconGlyph</c>, hoặc (template cũ) ký tự glyph.</param>
        public static void SetIcon(DependencyObject element, object? value) => element.SetValue(IconProperty, value);

        /// <summary>Lấy <see cref="Icon"/> đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns>Giá trị biểu tượng, hoặc <see langword="null"/> nếu chưa gán.</returns>
        public static object? GetIcon(DependencyObject element) => element.GetValue(IconProperty);

        /// <summary>
        /// Font chữ đi kèm khi <see cref="Icon"/> vẫn là ký tự glyph (tương thích ngược).
        /// Với Kind mới thì không cần. Trong XAML: <c>ui:Element.FontFamilyIcon="{StaticResource FontAwesome_Regular}"</c>.
        /// </summary>
        /// <remarks>Mặc định <see langword="null"/>.</remarks>
        public static readonly DependencyProperty FontFamilyIconProperty = DependencyProperty.RegisterAttached("FontFamilyIcon",
            typeof(FontFamily), typeof(Element), new PropertyMetadata(null));

        /// <summary>Gán <see cref="FontFamilyIconProperty"/> lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value">Font chứa glyph (ví dụ khoá <c>FontAwesome_Solid</c>).</param>
        public static void SetFontFamilyIcon(DependencyObject element, FontFamily value) => element.SetValue(FontFamilyIconProperty, value);

        /// <summary>Lấy font đi kèm glyph đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns>Font đã gán, hoặc <see langword="null"/> nếu chưa gán.</returns>
        public static FontFamily GetFontFamilyIcon(DependencyObject element) => (FontFamily)element.GetValue(FontFamilyIconProperty);

        /// <summary>
        /// Đánh dấu phần tử ở trạng thái chỉ đọc (gắn, không phải <c>TextBox.IsReadOnly</c> của WPF).
        /// Trong XAML: <c>ui:Element.IsReadOnly="True"</c>.
        /// </summary>
        /// <remarks>Mặc định <see langword="false"/>.</remarks>
        public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.RegisterAttached("IsReadOnly",
            typeof(bool), typeof(Element), new PropertyMetadata(false));

        /// <summary>Gán trạng thái chỉ đọc gắn lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value"><see langword="true"/> nếu chỉ đọc.</param>
        public static void SetIsReadOnly(DependencyObject element, bool value) => element.SetValue(IsReadOnlyProperty, value);

        /// <summary>Lấy trạng thái chỉ đọc đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns><see langword="true"/> nếu đã đánh dấu chỉ đọc.</returns>
        public static bool GetIsReadOnly(DependencyObject element) => (bool)element.GetValue(IsReadOnlyProperty);

        /// <summary>
        /// Danh sách mục đang chọn, đồng bộ hai chiều với <see cref="DataGrid.SelectedItems"/>.
        /// Dùng để binding tập hợp chọn từ ViewModel. Trong XAML: <c>ui:Element.SelectedItems="{Binding SelectedItems}"</c>.
        /// </summary>
        /// <remarks>Mặc định <see langword="null"/>. Chỉ có hiệu lực khi gắn trên <see cref="DataGrid"/>.</remarks>
        public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.RegisterAttached("SelectedItems",
            typeof(IList), typeof(Element), new FrameworkPropertyMetadata(null, OnSelectedItemsChanged));

        /// <summary>Lấy danh sách mục đang chọn đã gắn trên phần tử.</summary>
        /// <param name="obj">Thường là một <see cref="DataGrid"/>.</param>
        /// <returns>Danh sách đã gắn, hoặc <see langword="null"/>.</returns>
        public static IList GetSelectedItems(DependencyObject obj)
            => (IList)obj.GetValue(SelectedItemsProperty);

        /// <summary>Gán danh sách mục đang chọn lên phần tử (thường là DataGrid).</summary>
        /// <param name="obj">Thường là một <see cref="DataGrid"/>.</param>
        /// <param name="value">Tập hợp sẽ được đồng bộ với <see cref="DataGrid.SelectedItems"/>.</param>
        public static void SetSelectedItems(DependencyObject obj, IList value)
            => obj.SetValue(SelectedItemsProperty, value);

        private static void OnSelectedItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DataGrid dataGrid)
            {
                dataGrid.SelectionChanged -= DataGrid_SelectionChanged;

                if (e.NewValue != null)
                {
                    dataGrid.SelectionChanged += DataGrid_SelectionChanged;
                    dataGrid.SelectedItems.Clear();

                    if (e.NewValue is IList list)
                    {
                        foreach (var item in list)
                            dataGrid.SelectedItems.Add(item);
                    }
                }
            }
        }

        private static void DataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is DataGrid dataGrid)
            {
                var selectedItems = GetSelectedItems(dataGrid);
                if (selectedItems == null) return;

                // Đồng bộ từ DataGrid sang ViewModel
                foreach (var item in e.RemovedItems)
                    if (selectedItems.Contains(item))
                        selectedItems.Remove(item);

                foreach (var item in e.AddedItems)
                    if (!selectedItems.Contains(item))
                        selectedItems.Add(item);
            }
        }

        /// <summary>
        /// Bán kính bo góc của control. Trong XAML: <c>ui:Element.CornerRadius="8"</c> hoặc <c>8,8,0,0</c>.
        /// </summary>
        /// <remarks>Mặc định <c>0,0,0,0</c>. Ảnh hưởng đo và vẽ.</remarks>
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(nameof(CornerRadius),
            typeof(CornerRadius), typeof(Element), new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Gán <see cref="CornerRadiusProperty"/> lên một phần tử.</summary>
        /// <param name="element">Phần tử nhận thuộc tính gắn.</param>
        /// <param name="value">Bán kính bo góc.</param>
        public static void SetCornerRadius(DependencyObject element, CornerRadius value) => element.SetValue(CornerRadiusProperty, value);

        /// <summary>Lấy bán kính bo góc đã gắn trên phần tử.</summary>
        /// <param name="element">Phần tử cần đọc.</param>
        /// <returns>Bán kính bo góc; mặc định tất cả cạnh bằng 0.</returns>
        public static CornerRadius GetCornerRadius(DependencyObject element) => (CornerRadius)element.GetValue(CornerRadiusProperty);

    }
}
