using System.Windows;
using System.Windows.Media;

namespace Contellation.Custom.Icons.BaseIcon.IconElements
{
    public class ImageIcon : IconElement
    {
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            nameof(Source),
            typeof(ImageSource),
            typeof(ImageIcon),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender,
                OnSourceChanged
            )
        );

        public ImageSource? Source
        {
            get => (ImageSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }

        protected System.Windows.Controls.Image? Image { get; set; }

        protected override UIElement InitializeChildren()
        {
            Image = new System.Windows.Controls.Image() { Source = Source, Stretch = Stretch.UniformToFill };

            return Image;
        }

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ImageIcon self = (ImageIcon)d;

            if (self.Image is null)
            {
                return;
            }

            self.Image.SetCurrentValue(System.Windows.Controls.Image.SourceProperty, (ImageSource?)e.NewValue);
        }
    }
}
