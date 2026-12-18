using Contellation.Custom.Events.Interactivity;
using Contellation.Custom.Extensions.Interactivity;
using Contellation.Custom.Interfaces;
using System.Globalization;
using System.Windows.Media.Animation;

namespace Contellation.Custom.Interactivities
{
    [ContentProperty(nameof(Actions))]
    public abstract class TriggerBase : Animatable, In_Behavior
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): associatedObject → _associatedObject, associatedObjectTypeConstraint → _associatedObjectTypeConstraint. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private DependencyObject _associatedObject;
        private Type _associatedObjectTypeConstraint;

        public TriggerActionCollection Actions
        {
            get
            {
                return (TriggerActionCollection)GetValue(ActionsProperty);
            }
        }
        private static readonly DependencyPropertyKey ActionsPropertyKey = DependencyProperty.RegisterReadOnly(nameof(Actions), typeof(TriggerActionCollection),
            typeof(TriggerBase), new FrameworkPropertyMetadata());

        public static readonly DependencyProperty ActionsProperty = ActionsPropertyKey.DependencyProperty;

        internal TriggerBase(Type associatedObjectTypeConstraint)
        {
            _associatedObjectTypeConstraint = associatedObjectTypeConstraint;
            TriggerActionCollection newCollection = new TriggerActionCollection();
            SetValue(ActionsPropertyKey, newCollection);
        }

        protected DependencyObject AssociatedObject
        {
            get
            {
                ReadPreamble();
                return _associatedObject;
            }
        }

        protected virtual Type AssociatedObjectTypeConstraint
        {
            get
            {
                ReadPreamble();
                return _associatedObjectTypeConstraint;
            }
        }

        public event EventHandler<PreviewInvokeEventArgs> PreviewInvoke;

        protected void InvokeActions(object parameter)
        {
            if (PreviewInvoke != null)
            {
                PreviewInvokeEventArgs previewInvokeEventArg = new PreviewInvokeEventArgs();
                PreviewInvoke(this, previewInvokeEventArg);
                if (previewInvokeEventArg.Cancelling == true)
                {
                    return;
                }
            }

            foreach (TriggerAction action in Actions)
            {
                action.CallInvoke(parameter);
            }
        }

        DependencyObject In_Behavior.AssociatedObject
        {
            get
            {
                return AssociatedObject;
            }
        }

        public void Attach(DependencyObject dependencyObject)
        {
            if (dependencyObject != AssociatedObject)
            {
                if (AssociatedObject != null)
                {
                    throw new InvalidOperationException(ExceptionStringTable.CannotHostTriggerMultipleTimesExceptionMessage);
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

                Actions.Attach(dependencyObject);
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
            Actions.Detach();
        }
        protected virtual void OnDetaching() { }

        protected override Freezable CreateInstanceCore()
        {
            Type classType = GetType();
            return (Freezable)Activator.CreateInstance(classType);
        }

    }
}
