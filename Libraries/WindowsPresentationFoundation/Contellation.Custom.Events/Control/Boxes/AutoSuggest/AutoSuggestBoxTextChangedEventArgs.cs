using Contellation.Custom.Enums.Control;
using System.ComponentModel.DataAnnotations;

namespace Contellation.Custom.Events.Control
{
    public sealed class AutoSuggestBoxTextChangedEventArgs : RoutedEventArgs
    {
        public AutoSuggestBoxTextChangedEventArgs(RoutedEvent eventArgs, object sender) : base(eventArgs, sender) { }

        [Required]
        public string Text { get; init; }

        [Required]
        public AutoSuggestionBoxTextChangeReason Reason { get; init; }
    }
}
