using System.Windows.Input;

namespace Contellation.Custom.Extensions.Inputs.Commands
{
    public static class ControlCommands
    {

        public static RoutedCommand Clear { get; } = new(nameof(Clear), typeof(ControlCommands));


        public static RoutedCommand Restore { get; } = new(nameof(Restore), typeof(ControlCommands));

        public static RoutedCommand Open { get; } = new(nameof(Open), typeof(ControlCommands));

        public static RoutedCommand Save { get; } = new(nameof(Save), typeof(ControlCommands));


        public static RoutedCommand Close { get; } = new(nameof(Close), typeof(ControlCommands));

        public static RoutedCommand Cancel { get; } = new(nameof(Cancel), typeof(ControlCommands));

        public static RoutedCommand Confirm { get; } = new(nameof(Confirm), typeof(ControlCommands));

        public static RoutedCommand Yes { get; } = new(nameof(Yes), typeof(ControlCommands));

        public static RoutedCommand No { get; } = new(nameof(No), typeof(ControlCommands));

        public static RoutedCommand CloseAll { get; } = new(nameof(CloseAll), typeof(ControlCommands));

        public static RoutedCommand CloseOther { get; } = new(nameof(CloseOther), typeof(ControlCommands));

    }
}
