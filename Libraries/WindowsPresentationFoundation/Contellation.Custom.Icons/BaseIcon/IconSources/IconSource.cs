using Contellation.Custom.Icons.BaseIcon.IconElements;
using System.Windows;
using System.Windows.Media;

namespace Contellation.Custom.Icons.BaseIcon.IconSources
{
    public abstract class IconSource : DependencyObject
    {
        public static readonly DependencyProperty ForegroundProperty = DependencyProperty.Register(
            nameof(Foreground),
            typeof(Brush),
            typeof(IconSource),
            new FrameworkPropertyMetadata(SystemColors.ControlTextBrush)
        );

        public Brush Foreground
        {
            get => (Brush)GetValue(ForegroundProperty);
            set => SetValue(ForegroundProperty, value);
        }

        public abstract IconElement CreateIconElement();
    }
}
