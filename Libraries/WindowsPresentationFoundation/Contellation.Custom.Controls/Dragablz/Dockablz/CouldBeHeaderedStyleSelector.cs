using System.Windows;
using System.Windows.Controls;

namespace Contellation.Custom.Controls.Dragablz.Dockablz
{
    public class CouldBeHeaderedStyleSelector : StyleSelector
    {
        public Style NonHeaderedStyle { get; set; } = null!;

        public Style HeaderedStyle { get; set; } = null!;

        public override Style SelectStyle(object item, DependencyObject container)
        {
            return container is HeaderedDragablzItem || container is HeaderedContentControl
                ? HeaderedStyle
                : NonHeaderedStyle;
        }
    }
}
