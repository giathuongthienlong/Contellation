using Contellation.Custom.Enums.Control.Placements;
using System.ComponentModel;

namespace Contellation.Custom.Controls
{

    public class ToggleSwitch : System.Windows.Controls.Primitives.ToggleButton
    {
        /// <summary>Dùng style mặc định riêng của <see cref="ToggleSwitch"/> (Themes/Generic.xaml).</summary>
        static ToggleSwitch()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ToggleSwitch), new FrameworkPropertyMetadata(typeof(ToggleSwitch)));
        }

        /// <summary>Identifies the <see cref="OffContent"/> dependency property.</summary>
        public static readonly DependencyProperty OffContentProperty = DependencyProperty.Register(
            nameof(OffContent),
            typeof(object),
            typeof(ToggleSwitch),
            new PropertyMetadata(null)
        );

        public static readonly DependencyProperty OnContentProperty = DependencyProperty.Register(
            nameof(OnContent),
            typeof(object),
            typeof(ToggleSwitch),
            new PropertyMetadata(null)
        );

        public static readonly DependencyProperty LabelPositionProperty = DependencyProperty.Register(
            nameof(LabelPosition),
            typeof(HorizontalPlacement),
            typeof(ToggleSwitch),
            new FrameworkPropertyMetadata(
                HorizontalPlacement.Right,
                FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsMeasure
            )
        );

        [Bindable(true)]
        public object? OffContent
        {
            get => GetValue(OffContentProperty);
            set => SetValue(OffContentProperty, value);
        }

        [Bindable(true)]
        public object? OnContent
        {
            get => GetValue(OnContentProperty);
            set => SetValue(OnContentProperty, value);
        }

        [System.ComponentModel.Bindable(true)]
        [System.ComponentModel.Category("Layout")]
        public HorizontalPlacement LabelPosition
        {
            get => (HorizontalPlacement)GetValue(LabelPositionProperty);
            set => SetValue(LabelPositionProperty, value);
        }
    }
}
