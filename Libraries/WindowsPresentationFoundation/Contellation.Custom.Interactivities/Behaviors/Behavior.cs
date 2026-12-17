using Contellation.Custom.Extensions.Interactivity;
using Contellation.Custom.Interfaces;
using System.Globalization;
using System.Windows.Media.Animation;

namespace Contellation.Custom.Interactivities
{
    public abstract class Behavior : Animatable, In_Behavior
    {

        internal event EventHandler AssociatedObjectChanged;

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): associatedType → _associatedType. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Type _associatedType;
        protected Type AssociatedType
        {
            get
            {
                ReadPreamble();
                return _associatedType;
            }
        }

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

        internal Behavior(Type associatedType)
        {
            _associatedType = associatedType;
        }

        DependencyObject In_Behavior.AssociatedObject { get { return AssociatedObject; } }

        public void Attach(DependencyObject dependencyObject)
        {
            if (dependencyObject != AssociatedObject)
            {
                if (AssociatedObject != null)
                {
                    throw new InvalidOperationException(ExceptionStringTable.CannotHostBehaviorMultipleTimesExceptionMessage);
                }

                if (dependencyObject != null && !AssociatedType.IsAssignableFrom(dependencyObject.GetType()))
                {
                    throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture,
                        ExceptionStringTable.TypeConstraintViolatedExceptionMessage, GetType().Name,
                        dependencyObject.GetType().Name, AssociatedType.Name));
                }

                WritePreamble();
                _associatedObject = dependencyObject;
                WritePostscript();
                OnAssociatedObjectChanged();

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
            OnAssociatedObjectChanged();
        }
        protected virtual void OnDetaching() { }

        protected override Freezable CreateInstanceCore()
        {
            Type classType = GetType();
            return (Freezable)Activator.CreateInstance(classType);
        }

        private void OnAssociatedObjectChanged()
        {
            if (AssociatedObjectChanged != null)
            {
                AssociatedObjectChanged(this, new EventArgs());
            }
        }

    }
}
