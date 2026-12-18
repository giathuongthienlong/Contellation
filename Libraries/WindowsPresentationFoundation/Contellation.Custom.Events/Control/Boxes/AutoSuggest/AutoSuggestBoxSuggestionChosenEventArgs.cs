using System.ComponentModel.DataAnnotations;

namespace Contellation.Custom.Events.Control
{
    public sealed class AutoSuggestBoxSuggestionChosenEventArgs : RoutedEventArgs
    {
        public AutoSuggestBoxSuggestionChosenEventArgs(RoutedEvent eventArgs, object sender) : base(eventArgs, sender) { }

        [Required]
        public object SelectedItem { get; init; }
    }
}
