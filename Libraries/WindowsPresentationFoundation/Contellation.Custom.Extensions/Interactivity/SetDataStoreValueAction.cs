using Contellation.Custom.Interactivities;

namespace Contellation.Custom.Extensions.Interactivity
{
    [DefaultTrigger(typeof(UIElement), typeof(Events.Interactivity.EventTrigger), "Loaded")]
    public class SetDataStoreValueAction : ChangePropertyAction { }
}
