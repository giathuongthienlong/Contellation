using Contellation.Custom.Enums.Icon;
using Contellation.Custom.Helpers.Icon;
using System.Windows.Media;

namespace Contellation.Custom.Icons.FoneBase.ToGeometries
{
    public class ToGeometry : ToGeometryBase<IconType>
    {
        private IconFont _iconFont = IconFont.Auto;

        public ToGeometry(IconType icon) : base(icon) { }

        public IconFont IconFont
        {
            get => _iconFont;
            set
            {
                if (_iconFont.Equals(value)) return;
                _iconFont = value;
                UpdateGeometry();
            }
        }

        protected override Typeface TypefaceFor(IconType icon) { return IconHelper.TypefaceFor(icon, _iconFont); }
    }
}
