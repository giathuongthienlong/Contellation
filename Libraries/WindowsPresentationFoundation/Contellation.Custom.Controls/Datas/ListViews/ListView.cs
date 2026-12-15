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

        public ListView() { Loaded += OnLoaded; }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnLoaded; /// prevent memory leaks

            /// Setup initial ViewState and hook into View property changes
            var descriptor = DependencyPropertyDescriptor.FromProperty(System.Windows.Controls.ListView.ViewProperty, typeof(System.Windows.Controls.ListView));
            descriptor?.AddValueChanged(this, OnViewPropertyChanged);
            UpdateViewState(); /// set the initial state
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
