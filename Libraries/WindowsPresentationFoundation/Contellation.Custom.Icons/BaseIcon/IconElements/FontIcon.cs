using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using FontFamily = System.Windows.Media.FontFamily;
using FontStyle = System.Windows.FontStyle;
using SystemFonts = System.Windows.SystemFonts;

namespace Contellation.Custom.Icons.BaseIcon.IconElements
{
    public class FontIcon : IconElement
    {
        public static readonly DependencyProperty FontFamilyProperty = DependencyProperty.Register(
            nameof(FontFamily),
            typeof(FontFamily),
            typeof(FontIcon),
            new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily, OnFontFamilyChanged)
        );

        public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(
            typeof(FontIcon),
            new FrameworkPropertyMetadata(
                SystemFonts.MessageFontSize,
                FrameworkPropertyMetadataOptions.Inherits,
                OnFontSizeChanged
            )
        );

        public static readonly DependencyProperty FontStyleProperty = DependencyProperty.Register(
            nameof(FontStyle),
            typeof(FontStyle),
            typeof(FontIcon),
            new FrameworkPropertyMetadata(FontStyles.Normal, OnFontStyleChanged)
        );

        public static readonly DependencyProperty FontWeightProperty = DependencyProperty.Register(
            nameof(FontWeight),
            typeof(FontWeight),
            typeof(FontIcon),
            new FrameworkPropertyMetadata(FontWeights.Normal, OnFontWeightChanged)
        );

        public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
            nameof(Glyph),
            typeof(string),
            typeof(FontIcon),
            new FrameworkPropertyMetadata(string.Empty, OnGlyphChanged)
        );

        [Localizability(LocalizationCategory.Font)]
        public FontFamily FontFamily
        {
            get => (FontFamily)GetValue(FontFamilyProperty);
            set => SetValue(FontFamilyProperty, value);
        }

        [Localizability(LocalizationCategory.None)]
        public double FontSize
        {
            get => (double)GetValue(FontSizeProperty);
            set => SetValue(FontSizeProperty, value);
        }

        public FontStyle FontStyle
        {
            get => (FontStyle)GetValue(FontStyleProperty);
            set => SetValue(FontStyleProperty, value);
        }

        public FontWeight FontWeight
        {
            get => (FontWeight)GetValue(FontWeightProperty);
            set => SetValue(FontWeightProperty, value);
        }

        public string Glyph
        {
            get => (string)GetValue(GlyphProperty);
            set => SetValue(GlyphProperty, value);
        }

        protected TextBlock? TextBlock { get; set; }

        public FontIcon()
        {
            //SetCurrentValue(FontSizeProperty, UiApplication.Current.Resources["DefaultIconFontSize"]);
        }

        protected override UIElement InitializeChildren()
        {
            TextBlock = new TextBlock
            {
                Style = null,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                FontFamily = FontFamily,
                FontSize = FontSize,
                FontStyle = FontStyle,
                FontWeight = FontWeight,
                Text = Glyph,
                Visibility = Visibility.Visible,
                Focusable = false,
            };

            SetCurrentValue(FocusableProperty, false);

            return TextBlock;
        }

        private static void OnFontFamilyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (FontIcon)d;
            if (self.TextBlock is null)
            {
                return;
            }

            self.TextBlock.SetCurrentValue(
                System.Windows.Controls.TextBlock.FontFamilyProperty,
                (FontFamily)e.NewValue
            );
        }

        private static void OnFontSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (FontIcon)d;
            if (self.TextBlock is null)
            {
                return;
            }

            self.TextBlock.SetCurrentValue(
                System.Windows.Controls.TextBlock.FontSizeProperty,
                (double)e.NewValue
            );
        }

        private static void OnFontStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (FontIcon)d;
            if (self.TextBlock is null)
            {
                return;
            }

            self.TextBlock.SetCurrentValue(
                System.Windows.Controls.TextBlock.FontStyleProperty,
                (FontStyle)e.NewValue
            );
        }

        private static void OnFontWeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (FontIcon)d;
            if (self.TextBlock is null)
            {
                return;
            }

            self.TextBlock.SetCurrentValue(
                System.Windows.Controls.TextBlock.FontWeightProperty,
                (FontWeight)e.NewValue
            );
        }

        private static void OnGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (FontIcon)d;
            if (self.TextBlock is null)
            {
                return;
            }

            self.TextBlock.SetCurrentValue(System.Windows.Controls.TextBlock.TextProperty, (string)e.NewValue);
        }
    }
}
