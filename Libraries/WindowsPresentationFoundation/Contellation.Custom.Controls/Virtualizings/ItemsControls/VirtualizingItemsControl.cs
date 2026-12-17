using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    public class VirtualizingItemsControl : System.Windows.Controls.ItemsControl
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static VirtualizingItemsControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(VirtualizingItemsControl), new FrameworkPropertyMetadata(typeof(VirtualizingItemsControl)));
        }

        public VirtualizationCacheLengthUnit CacheLengthUnit
        {
            get => VirtualizingPanel.GetCacheLengthUnit(this);
            set
            {
                SetValue(CacheLengthUnitProperty, value);
                VirtualizingPanel.SetCacheLengthUnit(this, value);
            }
        }
        public static readonly DependencyProperty CacheLengthUnitProperty = DependencyProperty.Register(nameof(CacheLengthUnit),
            typeof(VirtualizationCacheLengthUnit), typeof(VirtualizingItemsControl), new FrameworkPropertyMetadata(VirtualizationCacheLengthUnit.Page));

        public VirtualizingItemsControl()
        {
            VirtualizingPanel.SetCacheLengthUnit(this, CacheLengthUnit);
            VirtualizingPanel.SetCacheLength(this, new VirtualizationCacheLength(1));
            VirtualizingPanel.SetIsVirtualizingWhenGrouping(this, true);
        }
    }
}
