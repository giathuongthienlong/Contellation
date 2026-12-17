using Contellation.Custom.Extensions.Interactivity;
using Contellation.Custom.Interfaces;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;

namespace Contellation.Custom.Interactivities
{
    [DefaultTrigger(typeof(UIElement), typeof(EventTrigger), "MouseLeftButtonDown")]
    [DefaultTrigger(typeof(ButtonBase), typeof(EventTrigger), "Click")]
    public abstract class TriggerAction : Animatable, In_Behavior
    {

        public bool IsEnabled
        {
            get { return (bool)GetValue(IsEnabledProperty); }
            set { SetValue(IsEnabledProperty, value); }
        }
        public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(nameof(IsEnabled), typeof(bool),
            typeof(TriggerAction), new FrameworkPropertyMetadata(true));

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): associatedObject → _associatedObject. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private DependencyObject _associatedObject;
        protected DependencyObject AssociatedObject
        {
            get
            {
                ReadPreamble();
                return _associatedObject;
            }
        }

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): associatedObjectTypeConstraint → _associatedObjectTypeConstraint. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Type _associatedObjectTypeConstraint;
        protected virtual Type AssociatedObjectTypeConstraint { get { ReadPreamble(); return _associatedObjectTypeConstraint; } }

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): isHosted → _isHosted. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private bool _isHosted;
        internal bool IsHosted
        {
            get
            {
                ReadPreamble();
                return _isHosted;
            }
            set
            {
                WritePreamble();
                _isHosted = value;
                WritePostscript();
            }
        }

        internal TriggerAction(Type associatedObjectTypeConstraint)
        {
            _associatedObjectTypeConstraint = associatedObjectTypeConstraint;
        }

        internal void CallInvoke(object parameter)
        {
            if (IsEnabled)
            {
                Invoke(parameter);
            }
        }

        protected abstract void Invoke(object parameter);

        public void Attach(DependencyObject dependencyObject)
        {
            if (dependencyObject != AssociatedObject)
            {
                if (AssociatedObject != null)
                {
                    throw new InvalidOperationException(ExceptionStringTable.CannotHostTriggerActionMultipleTimesExceptionMessage);
                }

                if (dependencyObject != null && !AssociatedObjectTypeConstraint.IsAssignableFrom(dependencyObject.GetType()))
                {
                    throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture,
                        ExceptionStringTable.TypeConstraintViolatedExceptionMessage, GetType().Name,
                        dependencyObject.GetType().Name, AssociatedObjectTypeConstraint.Name));
                }

                WritePreamble();
                _associatedObject = dependencyObject;
                WritePostscript();

                OnAttached();
            }
        }
        protected virtual void OnAttached() { }

        public void Detach()
        {
            OnDetaching();
            WritePreamble();
            _associatedObject = null;
            WritePostscript();
        }
        protected virtual void OnDetaching() { }

        protected override Freezable CreateInstanceCore()
        {
            Type classType = GetType();
            return (Freezable)Activator.CreateInstance(classType);
        }

        DependencyObject In_Behavior.AssociatedObject
        {
            get { return AssociatedObject; }
        }
    }
}
