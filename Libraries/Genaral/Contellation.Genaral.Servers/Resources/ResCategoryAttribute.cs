using System.ComponentModel;

namespace Core.Data
{
    [AttributeUsage(AttributeTargets.All)]
    internal sealed class ResCategoryAttribute : CategoryAttribute
    {
        public ResCategoryAttribute(string category) : base(category) { }

        protected override string GetLocalizedString(string value)
        {
            return StringsHelper.GetString(value);
        }
    }
}
