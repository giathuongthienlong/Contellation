using Contellation.Custom.Interactivities;
using System.Reflection;
using System.Windows.Data;

namespace Contellation.Custom.Helpers.Interactivity
{
    internal static class DataBindingHelper
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): DependenciesPropertyCache → _dependenciesPropertyCache. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static Dictionary<Type, IList<DependencyProperty>> _dependenciesPropertyCache = new Dictionary<Type, IList<DependencyProperty>>();

        public static void EnsureDataBindingUpToDateOnMembers(DependencyObject dpObject)
        {
            IList<DependencyProperty> dpList = null;

            if (!_dependenciesPropertyCache.TryGetValue(dpObject.GetType(), out dpList))
            {
                dpList = new List<DependencyProperty>();
                Type type = dpObject.GetType();

                while (type != null)
                {
                    FieldInfo[] fieldInfos = type.GetFields();

                    foreach (FieldInfo fieldInfo in fieldInfos)
                    {
                        if (fieldInfo.IsPublic &&
                            fieldInfo.FieldType == typeof(DependencyProperty))
                        {
                            DependencyProperty property = fieldInfo.GetValue(null) as DependencyProperty;
                            if (property != null)
                            {
                                dpList.Add(property);
                            }
                        }
                    }

                    type = type.BaseType;
                }
                // Cache the list of DP for performance gain
                _dependenciesPropertyCache[dpObject.GetType()] = dpList;
            }

            if (dpList == null)
            {
                return;
            }

            foreach (DependencyProperty property in dpList)
            {
                EnsureBindingUpToDate(dpObject, property);
            }

        }

        public static void EnsureDataBindingOnActionsUpToDate(TriggerBase<DependencyObject> trigger)
        {
            foreach (Interactivities.TriggerAction action in trigger.Actions)
            {
                EnsureDataBindingUpToDateOnMembers(action);
            }
        }

        public static void EnsureBindingUpToDate(DependencyObject target, DependencyProperty dp)
        {
            BindingExpression binding = BindingOperations.GetBindingExpression(target, dp);
            if (binding != null)
            {
                binding.UpdateTarget();
            }
        }
    }
}
