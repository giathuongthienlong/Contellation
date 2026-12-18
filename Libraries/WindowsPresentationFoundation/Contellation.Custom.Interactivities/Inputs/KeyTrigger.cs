using Contellation.Custom.Enums.Interactivity;
using Contellation.Custom.Events.Interactivity;
using System.Windows.Input;

namespace Contellation.Custom.Interactivities.Inputs
{
    public class KeyTrigger : EventTriggerBase<UIElement>
    {
        public Key Key
        {
            get { return (Key)this.GetValue(KeyTrigger.KeyProperty); }
            set { this.SetValue(KeyTrigger.KeyProperty, value); }
        }
        public static readonly DependencyProperty KeyProperty = DependencyProperty.Register(nameof(Key), typeof(Key),
            typeof(KeyTrigger));

        public ModifierKeys Modifiers
        {
            get { return (ModifierKeys)this.GetValue(KeyTrigger.ModifiersProperty); }
            set { this.SetValue(KeyTrigger.ModifiersProperty, value); }
        }
        public static readonly DependencyProperty ModifiersProperty = DependencyProperty.Register(nameof(Modifiers), typeof(ModifierKeys),
            typeof(KeyTrigger));

        public bool ActiveOnFocus
        {
            get { return (bool)this.GetValue(KeyTrigger.ActiveOnFocusProperty); }
            set { this.SetValue(KeyTrigger.ActiveOnFocusProperty, value); }
        }
        public static readonly DependencyProperty ActiveOnFocusProperty = DependencyProperty.Register(nameof(ActiveOnFocus), typeof(bool),
            typeof(KeyTrigger));

        public KeyTriggerFiredOn FiredOn
        {
            get { return (KeyTriggerFiredOn)this.GetValue(KeyTrigger.FiredOnProperty); }
            set { this.SetValue(KeyTrigger.FiredOnProperty, value); }
        }
        public static readonly DependencyProperty FiredOnProperty = DependencyProperty.Register(nameof(FiredOn), typeof(KeyTriggerFiredOn),
            typeof(KeyTrigger));

        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): targetElement → _targetElement. Chỉ là private nên không ảnh hưởng API.
        private UIElement _targetElement;

        protected override string GetEventName()
        {
            return "Loaded";
        }

        private void OnKeyPress(object sender, KeyEventArgs e)
        {
            bool isKeyMatch = e.Key == this.Key;

            ModifierKeys actualModifiers = GetActualModifiers();

            bool isModifiersMatch = actualModifiers == this.Modifiers;

            if (isKeyMatch && isModifiersMatch)
            {
                this.InvokeActions(e);
            }
        }

        private static ModifierKeys GetActualModifiers()
        {
            ModifierKeys actualModifiers = ModifierKeys.None;

            if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
            {
                actualModifiers |= ModifierKeys.Control;
            }
            if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
            {
                actualModifiers |= ModifierKeys.Shift;
            }
            if (Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt) || Keyboard.IsKeyDown(Key.System))
            {
                actualModifiers |= ModifierKeys.Alt;
            }

            return actualModifiers;
        }

        protected override void OnEvent(EventArgs eventArgs)
        {
            if (this.ActiveOnFocus)
            {
                _targetElement = this.Source;
            }
            else
            {
                _targetElement = KeyTrigger.GetRoot(this.Source);
            }

            if (this.FiredOn == KeyTriggerFiredOn.KeyDown)
            {
                _targetElement.KeyDown += this.OnKeyPress;
            }
            else
            {
                _targetElement.KeyUp += this.OnKeyPress;
            }

            UnregisterLoaded(Source as FrameworkElement);
        }

        protected override void OnDetaching()
        {
            if (_targetElement != null)
            {
                if (this.FiredOn == KeyTriggerFiredOn.KeyDown)
                {
                    _targetElement.KeyDown -= this.OnKeyPress;
                }
                else
                {
                    _targetElement.KeyUp -= this.OnKeyPress;
                }
            }

            base.OnDetaching();
        }

        private static UIElement GetRoot(DependencyObject current)
        {
            UIElement last = null;

            while (current != null)
            {
                last = current as UIElement;
                current = VisualTreeHelper.GetParent(current);
            }

            return last;
        }
    }
}
