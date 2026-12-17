using Contellation.Custom.Enums.Control.DataGrid;
using System.ComponentModel;

namespace Contellation.Custom.Controls
{
    public class ListView : System.Windows.Controls.ListView
    {
        public ListViewViewState ViewState
        {
            get { return (ListViewViewState)GetValue(ViewStateProperty); }
            set { SetValue(ViewStateProperty, value); }
        }
        public static readonly DependencyProperty ViewStateProperty = DependencyProperty.Register(nameof(ViewState), typeof(ListViewViewState),
            typeof(ListView), new FrameworkPropertyMetadata(ListViewViewState.Default, OnViewStateChanged));

        private static void OnViewStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ListView self) { return; }

            self.OnViewStateChanged(e);
        }

        protected virtual void OnViewStateChanged(DependencyPropertyChangedEventArgs e)
        {
            /// Hook for derived classes to react to ViewState property changes
        }

        // Sửa rò rỉ bộ nhớ: AddValueChanged giữ tham chiếu mạnh tới ListView mãi mãi (trước đây không bao giờ RemoveValueChanged).
        // Nay gắn khi Loaded và gỡ khi Unloaded; Loaded có thể chạy nhiều lần (đổi tab) nên không tự gỡ handler Loaded nữa.
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): ViewDescriptor → _viewDescriptor. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly DependencyPropertyDescriptor? _viewDescriptor =
            DependencyPropertyDescriptor.FromProperty(System.Windows.Controls.ListView.ViewProperty, typeof(System.Windows.Controls.ListView));

        public ListView()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _viewDescriptor?.RemoveValueChanged(this, OnViewPropertyChanged);
            _viewDescriptor?.AddValueChanged(this, OnViewPropertyChanged);
            UpdateViewState(); /// set the initial state
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _viewDescriptor?.RemoveValueChanged(this, OnViewPropertyChanged);
        }

        private void OnViewPropertyChanged(object? sender, EventArgs e)
        {
            UpdateViewState();
        }

        private void UpdateViewState()
        {
            ListViewViewState viewState = View switch
            {
                System.Windows.Controls.GridView => ListViewViewState.GridView,
                null => ListViewViewState.Default,
                _ => ListViewViewState.Default
            };

            SetCurrentValue(ViewStateProperty, viewState);
        }

        static ListView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ListView), new FrameworkPropertyMetadata(typeof(ListView)));
        }

        protected override DependencyObject GetContainerForItemOverride() { return new ListViewItem(); }

        protected override bool IsItemItsOwnContainerOverride(object item) { return item is ListViewItem; }
    }
}
