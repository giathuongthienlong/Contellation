using Contellation.Custom.Enums.Icon.BaseIcon;
using Contellation.Custom.Extensions.Icon;
using System.Text;
using System.Windows;

namespace Contellation.Custom.Icons.BaseIcon.IconElements
{
    public class SymbolIcon : FontIcon
    {
        public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
            nameof(Symbol),
            typeof(SymbolRegular),
            typeof(SymbolIcon),
            new PropertyMetadata(SymbolRegular.Empty, static (o, _) => ((SymbolIcon)o).OnGlyphChanged())
        );

        public static readonly DependencyProperty FilledProperty = DependencyProperty.Register(
            nameof(Filled),
            typeof(bool),
            typeof(SymbolIcon),
            new PropertyMetadata(false, OnFilledChanged)
        );

        public SymbolRegular Symbol
        {
            get => (SymbolRegular)GetValue(SymbolProperty);
            set => SetValue(SymbolProperty, value);
        }

        public bool Filled
        {
            get => (bool)GetValue(FilledProperty);
            set => SetValue(FilledProperty, value);
        }

        public SymbolIcon() { }

        public SymbolIcon(SymbolRegular symbol, double fontSize = 14, bool filled = false)
        {
            Symbol = symbol;
            Filled = filled;
            FontSize = fontSize;
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);

            SetFontReference();
        }

        private void OnGlyphChanged()
        {
            if (Filled)
            {
                SetCurrentValue(GlyphProperty, Symbol.Swap().GetString());
            }
            else
            {
                SetCurrentValue(GlyphProperty, Symbol.GetString());
            }
        }

        private void SetFontReference()
        {
            SetResourceReference(FontFamilyProperty, Filled ? "FluentSystemIconsFilled" : "FluentSystemIcons");
        }

        private static void OnFilledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var self = (SymbolIcon)d;
            self.SetFontReference();
            self.OnGlyphChanged();
        }
    }
}
