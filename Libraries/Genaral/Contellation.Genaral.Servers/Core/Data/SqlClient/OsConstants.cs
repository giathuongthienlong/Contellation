namespace Core.Data.SqlClient
{
    internal static class OsConstants
    {
#if NET
        internal static bool IsWindows => OperatingSystem.IsWindows();
#else
    internal static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
#endif

#if NET
        internal static bool IsLinux => OperatingSystem.IsLinux();
#else
    internal static bool IsLinux => RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
#endif

#if NET
        internal static bool IsMacOS => OperatingSystem.IsMacOS();
#else
    internal static bool IsMacOS => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
#endif

#if NET
        internal static bool IsFreeBSD => OperatingSystem.IsFreeBSD();
#endif
    }
}
