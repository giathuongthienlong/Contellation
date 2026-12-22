namespace Core.Data.SqlServer
{
    [global::System.CodeDom.Compiler.GeneratedCodeAttribute("System.Resources.Tools.StronglyTypedResourceBuilder", "16.0.0.0")]
    [global::System.Diagnostics.DebuggerNonUserCodeAttribute()]
    [global::System.Runtime.CompilerServices.CompilerGeneratedAttribute()]
    internal class Strings
    {
        private static global::System.Resources.ResourceManager resourceMan;

        private static global::System.Globalization.CultureInfo resourceCulture;

        [global::System.Diagnostics.CodeAnalysis.SuppressMessageAttribute("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
        internal Strings()
        {
        }

        [global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Advanced)]
        internal static global::System.Resources.ResourceManager ResourceManager
        {
            get
            {
                if (object.ReferenceEquals(resourceMan, null))
                {
                    global::System.Resources.ResourceManager temp = new global::System.Resources.ResourceManager("Microsoft.SqlServer.Server.Strings", typeof(Strings).Assembly);
                    resourceMan = temp;
                }
                return resourceMan;
            }
        }

        [global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Advanced)]
        internal static global::System.Globalization.CultureInfo Culture
        {
            get
            {
                return resourceCulture;
            }
            set
            {
                resourceCulture = value;
            }
        }

        internal static string ADP_InvalidEnumerationValue
        {
            get
            {
                return ResourceManager.GetString("ADP_InvalidEnumerationValue", resourceCulture);
            }
        }

        internal static string ADP_NotSupportedEnumerationValue
        {
            get
            {
                return ResourceManager.GetString("ADP_NotSupportedEnumerationValue", resourceCulture);
            }
        }

        internal static string SqlUdt_InvalidUdtMessage
        {
            get
            {
                return ResourceManager.GetString("SqlUdt_InvalidUdtMessage", resourceCulture);
            }
        }

        internal static string SQLUDT_MaxByteSizeValue
        {
            get
            {
                return ResourceManager.GetString("SQLUDT_MaxByteSizeValue", resourceCulture);
            }
        }

        internal static string SqlUdtReason_NoUdtAttribute
        {
            get
            {
                return ResourceManager.GetString("SqlUdtReason_NoUdtAttribute", resourceCulture);
            }
        }
    }
}
