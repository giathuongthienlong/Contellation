using System.ComponentModel;

namespace Core.Data
{
    [AttributeUsage(AttributeTargets.All)]
    internal sealed class ResDescriptionAttribute : DescriptionAttribute
    {
        private bool replaced = false;

        public ResDescriptionAttribute(string description) : base(description) { }

        public override string Description
        {
            get
            {
                if (!replaced)
                {
                    replaced = true;
                    DescriptionValue = StringsHelper.GetString(base.Description);
                }
                return base.Description;
            }
        }
    }
}
