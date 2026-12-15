using Contellation.Custom.Enums.Control;
using Contellation.Custom.Events;
using Contellation.Custom.Extensions.Inputs;

namespace Contellation.Custom.Controls
{
    public class ThumbRate : System.Windows.Controls.Control
    {
        public ThumbRateState State
        {
            get { return (ThumbRateState)GetValue(StateProperty); }
            set { SetValue(StateProperty, value); }
        }
        public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(ThumbRateState),
            typeof(ThumbRate), new PropertyMetadata(ThumbRateState.None, OnStateChanged));

        public event TypedEventHandler<ThumbRate, RoutedEventArgs> StateChanged
        {
            add => AddHandler(StateChangedEvent, value);
            remove => RemoveHandler(StateChangedEvent, value);
        }
        public static readonly RoutedEvent StateChangedEvent = EventManager.RegisterRoutedEvent(nameof(StateChanged), RoutingStrategy.Bubble,
            typeof(TypedEventHandler<ThumbRate, RoutedEventArgs>), typeof(ThumbRate));

        public IRelayCommand TemplateButtonCommand => (IRelayCommand)GetValue(TemplateButtonCommandProperty);
        public static readonly DependencyProperty TemplateButtonCommandProperty = DependencyProperty.Register(nameof(TemplateButtonCommand),
            typeof(IRelayCommand), typeof(ThumbRate), new PropertyMetadata(null));

        // Thêm DefaultStyleKey để template từ theme được áp.
        static ThumbRate()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ThumbRate), new FrameworkPropertyMetadata(typeof(ThumbRate)));
        }

        public ThumbRate()
        {
            SetValue(TemplateButtonCommandProperty, new RelayCommand<ThumbRateState>(OnTemplateButtonClick));
        }

        protected virtual void OnTemplateButtonClick(ThumbRateState parameter)
        {
            if (State == parameter)
            {
                SetCurrentValue(StateProperty, ThumbRateState.None);
                return;
            }

            SetCurrentValue(StateProperty, parameter);
        }

        protected virtual void OnStateChanged(ThumbRateState previousState, ThumbRateState currentState)
        {
            RaiseEvent(new RoutedEventArgs(StateChangedEvent, this));
        }

        private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ThumbRate thumbRate) { return; }

            thumbRate.OnStateChanged((ThumbRateState)e.OldValue, (ThumbRateState)e.NewValue);
        }
    }
}
