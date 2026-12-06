using Contellation.Custom.Converters.Icon;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Contellation.Custom.Icons.BaseIcon.IconElements
{
    [TypeConverter(typeof(IconElementConverter))]
    public abstract class IconElement : FrameworkElement
    {
        static IconElement()
        {
            FocusableProperty.OverrideMetadata(typeof(IconElement), new FrameworkPropertyMetadata(false));
            KeyboardNavigation.IsTabStopProperty.OverrideMetadata(
                typeof(IconElement),
                new FrameworkPropertyMetadata(false)
            );
        }

        /// <summary>Identifies the <see cref="Foreground"/> dependency property.</summary>
        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(IconElement),
            new FrameworkPropertyMetadata(
                SystemColors.ControlTextBrush,
                FrameworkPropertyMetadataOptions.Inherits,
                static (d, args) => ((IconElement)d).OnForegroundChanged(args)
            )
        );

        public Brush Foreground
        {
            get => (Brush)GetValue(ForegroundProperty);
            set => SetValue(ForegroundProperty, value);
        }

        protected override int VisualChildrenCount => 1;

        private Grid? _layoutRoot;

        protected abstract UIElement InitializeChildren();

        protected virtual void OnForegroundChanged(DependencyPropertyChangedEventArgs args) { }

        private void EnsureLayoutRoot()
        {
            if (_layoutRoot != null)
            {
                return;
            }

            _layoutRoot = new Grid { Background = Brushes.Transparent, SnapsToDevicePixels = true };

            _ = _layoutRoot.Children.Add(InitializeChildren());

            AddVisualChild(_layoutRoot);
        }

        protected override Visual GetVisualChild(int index)
        {
            if (index != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "IconElement should have only 1 child");
            }

            EnsureLayoutRoot();
            return _layoutRoot!;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            EnsureLayoutRoot();

            _layoutRoot!.Measure(availableSize);
            return _layoutRoot.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            EnsureLayoutRoot();

            _layoutRoot!.Arrange(new Rect(default, finalSize));
            return finalSize;
        }

        public static object? Coerce(DependencyObject _, object? baseValue)
        {
            return baseValue switch
            {
                IconSourceElement iconSourceElement => iconSourceElement.CreateIconElement(),
                IconElement or null => baseValue,
                _ => throw new ArgumentException(
                    message: $"Expected either '{typeof(IconSourceElement)}' or '{typeof(IconElement)}' but got '{baseValue.GetType()}'.",
                    paramName: nameof(baseValue)
                ),
            };
        }
    }
}
