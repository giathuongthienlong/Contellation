using Contellation.Custom.Enums.Icon;
using Contellation.Custom.Helpers.Icon;
using Contellation.Custom.Icons.FoneBase.Images;
using System.Windows.Media;

namespace Contellation.Custom.Icons.Materials
{
    public class IconImage : IconImageBase<MaterialIcons>
    {
        protected override ImageSource ImageSourceFor(MaterialIcons icon)
        {
            var size = Math.Max(IconHelper.DefaultSize, Math.Max(ActualWidth, ActualHeight));
            return MaterialDesignFont.Wpf.Value.ToImageSource(icon, Foreground, size);
        }
    }
}
