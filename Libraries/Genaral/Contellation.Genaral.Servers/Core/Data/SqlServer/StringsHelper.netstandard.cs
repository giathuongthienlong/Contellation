using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace Core.Data.SqlServer
{
    internal class StringsHelper : Strings
    {
        static StringsHelper s_loader = null;
        ResourceManager _resources;

        internal StringsHelper()
        {
            _resources = new ResourceManager("Core.Data.SqlServer.Strings", GetType().Assembly);
        }

        private static StringsHelper GetLoader()
        {
            if (s_loader == null)
            {
                StringsHelper sr = new();
                Interlocked.CompareExchange(ref s_loader, sr, null);
            }
            return s_loader;
        }

        public static ResourceManager Resources => GetLoader()._resources;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool UsingResourceKeys()
        {
            return false;
        }

        public static string GetResourceString(string res)
        {
            StringsHelper sys = GetLoader();
            if (sys == null)
            {
                return null;
            }

            string temp = sys._resources.GetString(res, Culture);
            if (temp != null)
            {
                res = temp;
            }

            return res;
        }
        public static string GetString(string res, params object[] args)
        {
            res = GetResourceString(res);
            if (args != null && args.Length > 0)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string value = args[i] as string;
                    if (value != null && value.Length > 1024)
                    {
                        args[i] = value.Substring(0, 1024 - 3) + "...";
                    }
                }
                return string.Format(CultureInfo.CurrentCulture, res, args);
            }
            else
            {
                return res;
            }
        }

        public static string Format(string resourceFormat, params object[] args)
        {
            if (args != null)
            {
                if (UsingResourceKeys())
                {
                    return resourceFormat + string.Join(", ", args);
                }

                return string.Format(resourceFormat, args);
            }

            return resourceFormat;
        }

        public static string Format(string resourceFormat, object p1)
        {
            if (UsingResourceKeys())
            {
                return string.Join(", ", resourceFormat, p1);
            }

            return string.Format(resourceFormat, p1);
        }

        public static string Format(string resourceFormat, object p1, object p2)
        {
            if (UsingResourceKeys())
            {
                return string.Join(", ", resourceFormat, p1, p2);
            }

            return string.Format(resourceFormat, p1, p2);
        }

        public static string Format(string resourceFormat, object p1, object p2, object p3)
        {
            if (UsingResourceKeys())
            {
                return string.Join(", ", resourceFormat, p1, p2, p3);
            }

            return string.Format(resourceFormat, p1, p2, p3);
        }
    }
}
