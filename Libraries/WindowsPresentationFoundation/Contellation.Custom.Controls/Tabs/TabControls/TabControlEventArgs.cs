namespace Contellation.Custom.Controls
{
    // Thêm mới (mục 4): tham số sự kiện của TabControl kéo-thả.

    /// <summary>Sự kiện đóng thẻ (đặt <see cref="Cancel"/> = true để huỷ).</summary>
    public class TabClosingEventArgs : RoutedEventArgs
    {
        public TabClosingEventArgs(RoutedEvent routedEvent, object source, object item) : base(routedEvent, source) { Item = item; }
        /// <summary>Phần tử (dữ liệu hoặc TabItem) sắp bị đóng.</summary>
        public object Item { get; }
        public bool Cancel { get; set; }
    }

    /// <summary>Sự kiện yêu cầu tạo thẻ mới (nút +). Gán <see cref="NewItem"/> để quyết định phần tử được thêm.</summary>
    public class NewTabRequestedEventArgs : RoutedEventArgs
    {
        public NewTabRequestedEventArgs(RoutedEvent routedEvent, object source, object? newItem) : base(routedEvent, source) { NewItem = newItem; }
        public object? NewItem { get; set; }
    }

    /// <summary>Sự kiện thẻ được di chuyển (đổi vị trí trong cùng TabControl hoặc sang TabControl khác).</summary>
    public class TabMovedEventArgs : RoutedEventArgs
    {
        public TabMovedEventArgs(RoutedEvent routedEvent, object source, object item, TabControl from, int oldIndex, TabControl to, int newIndex)
            : base(routedEvent, source)
        {
            Item = item; SourceTabControl = from; OldIndex = oldIndex; TargetTabControl = to; NewIndex = newIndex;
        }
        public object Item { get; }
        public TabControl SourceTabControl { get; }
        public int OldIndex { get; }
        public TabControl TargetTabControl { get; }
        public int NewIndex { get; }
    }

    /// <summary>Sự kiện kéo thẻ ra cửa sổ mới (tear-out). Ở <see cref="TabControl.TabTearingOut"/> có thể đặt <see cref="Cancel"/>.</summary>
    public class TabTearOutEventArgs : RoutedEventArgs
    {
        public TabTearOutEventArgs(RoutedEvent routedEvent, object source, object item) : base(routedEvent, source) { Item = item; }
        public object Item { get; }
        public bool Cancel { get; set; }
        /// <summary>Cửa sổ mới (chỉ có ở <see cref="TabControl.TabTornOut"/>).</summary>
        public System.Windows.Window? Window { get; internal set; }
        /// <summary>TabControl trong cửa sổ mới.</summary>
        public TabControl? NewTabControl { get; internal set; }
    }
}
