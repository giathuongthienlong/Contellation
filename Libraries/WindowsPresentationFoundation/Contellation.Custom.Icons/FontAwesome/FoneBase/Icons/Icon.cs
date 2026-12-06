using Contellation.Custom.Enums.Icon;
using Contellation.Custom.Interfaces.Icon;

namespace Contellation.Custom.Icons.FoneBase.Icons
{
    public class Icon : IconBase<IconBlock, IconType>, In_IconFont
    {
        public Icon(IconType icon) : base(icon) { }

        public IconFont IconFont
        {
            get { return IconBlock.IconFont; }
            set { IconBlock.IconFont = value; }
        }
    }
}
