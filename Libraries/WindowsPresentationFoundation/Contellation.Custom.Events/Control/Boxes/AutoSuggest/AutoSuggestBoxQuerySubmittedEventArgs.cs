using System.ComponentModel.DataAnnotations;

namespace Contellation.Custom.Events.Control
{
    public sealed class AutoSuggestBoxQuerySubmittedEventArgs : RoutedEventArgs
    {
        public AutoSuggestBoxQuerySubmittedEventArgs(RoutedEvent eventArgs, object sender) : base(eventArgs, sender) { }

        [Required]
        public string QueryText { get; init; }
    }
}
