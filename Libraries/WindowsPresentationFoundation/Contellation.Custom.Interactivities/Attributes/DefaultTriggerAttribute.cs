using Contellation.Custom.Extensions.Interactivity;
using System.Collections;
using System.Globalization;

namespace Contellation.Custom.Interactivities
{
    [CLSCompliant(false)]
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class DefaultTriggerAttribute : Attribute
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): targetType → _targetType. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Type _targetType;
        public Type TargetType
        {
            get { return _targetType; }
        }

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): triggerType → _triggerType. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private Type _triggerType;
        public Type TriggerType
        {
            get { return _triggerType; }
        }

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): parameters → _parameters. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private object[] _parameters;
        public IEnumerable Parameters
        {
            get { return _parameters; }
        }

        public DefaultTriggerAttribute(Type targetType, Type triggerType, object parameter) : this(targetType, triggerType, new object[] { parameter })
        {
        }

        public DefaultTriggerAttribute(Type targetType, Type triggerType, params object[] parameters)
        {
            if (!typeof(TriggerBase).IsAssignableFrom(triggerType))
            {
                throw new ArgumentException(string.Format(CultureInfo.CurrentCulture,
                    ExceptionStringTable.DefaultTriggerAttributeInvalidTriggerTypeSpecifiedExceptionMessage, triggerType.Name));
            }


            _targetType = targetType;
            _triggerType = triggerType;
            _parameters = parameters;
        }

        public TriggerBase Instantiate()
        {
            object trigger = null;
            try
            {
                trigger = Activator.CreateInstance(TriggerType, _parameters);
            }
            catch
            {
            }
            return (TriggerBase)trigger;
        }
    }
}
