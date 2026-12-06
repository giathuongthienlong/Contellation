using Contellation.Custom.Enums.Icon;
using Contellation.Custom.Helpers.Icon;
using Contellation.Custom.Icons.FoneBase.Blocks;
using Contellation.Custom.Interfaces.Icon;
using System.Windows;
using System.Windows.Media;

namespace Contellation.Custom.Icons
{

    public class IconBlock : IconBlockBase<IconType>, In_IconFont
    {
        public IconBlock() : base(IconHelper.FontFor(IconType.Star, IconFont.Auto)) { }
        //public IconBlock() : base(IconType.Abacus.WpfFontFor())
        //{
        //}

        //protected override FontFamily FontFor(IconType icon)
        //{
        //    return icon.WpfFontFor(IconFont);
        //}

        public static readonly DependencyProperty IconFontProperty = DependencyProperty.Register(nameof(IconFont), typeof(IconFont), typeof(IconBlock),
            new PropertyMetadata(IconFont.Auto, OnIconFontPropertyChanged));

        private static void OnIconFontPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (!(d is IconBlock iconBlock)) { return; }
            iconBlock.SetValue(FontFamilyProperty, iconBlock.FontFor(iconBlock.Icon));
        }

        public IconFont IconFont
        {
            get { return (IconFont)GetValue(IconFontProperty); }
            set { SetValue(IconFontProperty, value); }
        }

        protected override FontFamily FontFor(IconType icon) { return IconHelper.FontFor(icon, IconFont); }
    }
}
