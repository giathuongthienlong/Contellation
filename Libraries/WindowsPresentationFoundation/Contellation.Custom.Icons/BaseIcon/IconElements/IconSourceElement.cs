using System.Windows;
using System.Windows.Markup;

namespace Contellation.Custom.Icons.BaseIcon.IconElements
{
    [ContentProperty(nameof(IconSources.IconSource))]
    public class IconSourceElement : IconElement
    {
        public static readonly DependencyProperty IconSourceProperty = DependencyProperty.Register(
            nameof(IconSources.IconSource),
            typeof(IconSources.IconSource),
            typeof(IconSourceElement),
            new FrameworkPropertyMetadata(null)
        );

        public IconSources.IconSource? IconSource
        {
            get => (IconSources.IconSource?)GetValue(IconSourceProperty);
            set => SetValue(IconSourceProperty, value);
        }

        protected override UIElement InitializeChildren()
        {
            // TODO: Come up with an elegant solution
            throw new InvalidOperationException($"Use {nameof(CreateIconElement)}");
        }

        public IconElement? CreateIconElement()
        {
            return IconSource?.CreateIconElement();
        }
    }
}
