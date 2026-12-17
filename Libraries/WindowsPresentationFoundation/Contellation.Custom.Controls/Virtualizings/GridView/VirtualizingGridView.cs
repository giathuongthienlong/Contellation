using Contellation.Custom.Enums.Control;
using System.Windows.Controls;
using System.Windows.Data;

namespace Contellation.Custom.Controls
{
    public class VirtualizingGridView : ListView
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static VirtualizingGridView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(VirtualizingGridView), new FrameworkPropertyMetadata(typeof(VirtualizingGridView)));
        }

        public Orientation Orientation
        {
            get { return (Orientation)GetValue(OrientationProperty); }
            set { SetValue(OrientationProperty, value); }
        }
        public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation),
            typeof(Orientation), typeof(VirtualizingGridView), new PropertyMetadata(Orientation.Vertical));

        public SpacingMode SpacingMode
        {
            get { return (SpacingMode)GetValue(SpacingModeProperty); }
            set { SetValue(SpacingModeProperty, value); }
        }
        /// <summary>Identifies the <see cref="SpacingMode"/> dependency property.</summary>
        public static readonly DependencyProperty SpacingModeProperty = DependencyProperty.Register(nameof(SpacingMode),
            typeof(SpacingMode), typeof(VirtualizingGridView), new PropertyMetadata(SpacingMode.Uniform));

        public bool StretchItems
        {
            get { return (bool)GetValue(StretchItemsProperty); }
            set { SetValue(StretchItemsProperty, value); }
        }
        /// <summary>Identifies the <see cref="StretchItems"/> dependency property.</summary>
        public static readonly DependencyProperty StretchItemsProperty = DependencyProperty.Register(nameof(StretchItems),
            typeof(bool), typeof(VirtualizingGridView), new PropertyMetadata(false));

        public VirtualizingGridView()
        {
            VirtualizingPanel.SetCacheLengthUnit(this, VirtualizationCacheLengthUnit.Page);
            VirtualizingPanel.SetCacheLength(this, new VirtualizationCacheLength(1));
            VirtualizingPanel.SetIsVirtualizingWhenGrouping(this, true);
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);

            InitializeItemsPanel();
        }

        protected virtual void InitializeItemsPanel()
        {
            var factory = new FrameworkElementFactory(typeof(VirtualizingWrapPanel));

            factory.SetBinding(
                VirtualizingWrapPanel.OrientationProperty,
                new Binding
                {
                    Source = this,
                    Path = new PropertyPath(nameof(Orientation)),
                    Mode = BindingMode.OneWay
                }
            );
            factory.SetBinding(
                VirtualizingWrapPanel.SpacingModeProperty,
                new Binding
                {
                    Source = this,
                    Path = new PropertyPath(nameof(SpacingMode)),
                    Mode = BindingMode.OneWay
                }
            );
            factory.SetBinding(
                VirtualizingWrapPanel.StretchItemsProperty,
                new Binding
                {
                    Source = this,
                    Path = new PropertyPath(nameof(StretchItems)),
                    Mode = BindingMode.OneWay
                }
            );

            SetCurrentValue(ItemsPanelProperty, new ItemsPanelTemplate(factory));
        }
    }
}
