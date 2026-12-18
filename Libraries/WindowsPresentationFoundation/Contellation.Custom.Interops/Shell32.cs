using Contellation.Custom.Properties;
using System.Runtime.InteropServices.ComTypes;

namespace Contellation.Custom.Interops
{
    // ReSharper disable IdentifierTypo
    // ReSharper disable InconsistentNaming
#pragma warning disable SA1307 // Accessible fields should begin with upper-case letter
#pragma warning disable SA1401 // Fields should be private

    /// <summary>
    /// The Windows UI provides users with access to a wide variety of objects necessary to run applications and manage the operating system.
    /// </summary>
    internal static class Shell32
    {
        /// <summary>
        /// DATAOBJ_GET_ITEM_FLAGS.  DOGIF_*.
        /// </summary>
        public enum DOGIF
        {
            DEFAULT = 0x0000,
            TRAVERSE_LINK = 0x0001, // if the item is a link get the target
            NO_HDROP = 0x0002, // don't fallback and use CF_HDROP clipboard format
            NO_URL = 0x0004, // don't fallback and use URL clipboard format
            ONLY_IF_ONE = 0x0008, // only return the item if there is one item in the array
        }

        /// <summary>
        /// Shell_NotifyIcon messages.  NIM_*
        /// </summary>
        public enum NIM : uint
        {
            ADD = 0,
            MODIFY = 1,
            DELETE = 2,
            SETFOCUS = 3,
            SETVERSION = 4,
        }

        /// <summary>
        /// Shell_NotifyIcon flags.  NIF_*
        /// </summary>
        [Flags]
        public enum NIF : uint
        {
            MESSAGE = 0x0001,
            ICON = 0x0002,
            TIP = 0x0004,
            STATE = 0x0008,
            INFO = 0x0010,
            GUID = 0x0020,

            /// <summary>
            /// Vista only.
            /// </summary>
            REALTIME = 0x0040,

            /// <summary>
            /// Vista only.
            /// </summary>
            SHOWTIP = 0x0080,

            XP_MASK = MESSAGE | ICON | STATE | INFO | GUID,
            VISTA_MASK = XP_MASK | REALTIME | SHOWTIP,
        }

        [StructLayout(LayoutKind.Sequential)]
        public class NOTIFYICONDATA
        {
            /// <summary>
            /// The size of this structure, in bytes.
            /// </summary>
            public int cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));

            /// <summary>
            /// A handle to the window that receives notifications associated with an icon in the notification area.
            /// </summary>
            public IntPtr hWnd;

            /// <summary>
            /// The application-defined identifier of the taskbar icon. The Shell uses either (hWnd plus uID) or guidItem to identify which icon to operate on when Shell_NotifyIcon is invoked.
            /// You can have multiple icons associated with a single hWnd by assigning each a different uID. If guidItem is specified, uID is ignored.
            /// </summary>
            public int uID;

            /// <summary>
            /// Flags that either indicate which of the other members of the structure contain valid data or provide additional information to the tooltip as to how it should display.
            /// </summary>
            public NIF uFlags;

            /// <summary>
            /// 0x00000001. The uCallbackMessage member is valid.
            /// </summary>
            public int uCallbackMessage;

            /// <summary>
            /// 0x00000002. The hIcon member is valid.
            /// </summary>
            public IntPtr hIcon;

            /// <summary>
            /// 0x00000004. The szTip member is valid.
            /// </summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x80)] // 128
            public string? szTip;

            /// <summary>
            /// The state of the icon.  There are two flags that can be set independently.
            /// NIS_HIDDEN = 1.  The icon is hidden.
            /// NIS_SHAREDICON = 2.  The icon is shared.
            /// </summary>
            public uint dwState;

            public uint dwStateMask;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x100)] // 256
            public string? szInfo;

            /// <summary>
            /// Prior to Vista this was a union of uTimeout and uVersion.  As of Vista, uTimeout has been deprecated.
            /// </summary>
            public uint uVersion; // Used with Shell_NotifyIcon flag NIM_SETVERSION.

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x40)] // 64
            public string? szInfoTitle;

            public uint dwInfoFlags;

            public Guid guidItem;

            // Vista only
            public IntPtr hBalloonIcon;
        }

        [DllImport(LibrariesDLL.Shell32, PreserveSig = false)]
        public static extern void SHGetItemFromDataObject(
            System.Runtime.InteropServices.ComTypes.IDataObject pdtobj,
            DOGIF dwFlags,
            [In] ref Guid riid,
            [Out, MarshalAs(UnmanagedType.Interface)] out object ppv
        );

        [DllImport(LibrariesDLL.Shell32)]
        public static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IBindCtx pbc,
            [In] ref Guid riid,
            [Out, MarshalAs(UnmanagedType.Interface)] out object ppv
        );

        [DllImport(LibrariesDLL.Shell32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool Shell_NotifyIcon([In] NIM dwMessage, [In] NOTIFYICONDATA lpdata);

        /// <summary>
        /// Sets the User Model AppID for the current process, enabling Windows to retrieve this ID
        /// </summary>
        /// <param name="AppID">The string ID to be assigned</param>
        [DllImport(LibrariesDLL.Shell32, PreserveSig = false)]
        public static extern void SetCurrentProcessExplicitAppUserModelID(
            [MarshalAs(UnmanagedType.LPWStr)] string AppID
        );

        /// <summary>
        /// Retrieves the User Model AppID that has been explicitly set for the current process via SetCurrentProcessExplicitAppUserModelID
        /// </summary>
        /// <param name="AppID">Out parameter that receives the string ID.</param>
        /// <returns>An HRESULT indicating success (S_OK) or failure of the operation. If the function fails, the returned AppID is null.</returns>
        [DllImport(LibrariesDLL.Shell32)]
        public static extern int GetCurrentProcessExplicitAppUserModelID(
            [Out, MarshalAs(UnmanagedType.LPWStr)] out string AppID
        );

        // ===================================================================================================
        // Thêm (TrayIcon): bản Unicode của NOTIFYICONDATA/Shell_NotifyIcon.
        // Bản cũ ở trên không khai báo CharSet → dùng Shell_NotifyIconA (ANSI) nên tooltip/balloon tiếng Việt bị lỗi dấu.
        // ui:TrayIcon dùng bản W dưới đây; bản cũ giữ nguyên để NotifyIcon hiện có không đổi hành vi.
        // ===================================================================================================

        /// <summary>Cờ biểu tượng của balloon (NIIF_*).</summary>
        [Flags]
        public enum NIIF : uint
        {
            NONE = 0x0,
            INFO = 0x1,
            WARNING = 0x2,
            ERROR = 0x3,
            USER = 0x4,
            NOSOUND = 0x10,
            LARGE_ICON = 0x20,
            RESPECT_QUIET_TIME = 0x80,
        }

        /// <summary>Thông điệp balloon gửi về cửa sổ callback (NIN_*), nằm trong LOWORD của lParam.</summary>
        public const int NIN_BALLOONSHOW = 0x0402;
        public const int NIN_BALLOONHIDE = 0x0403;
        public const int NIN_BALLOONTIMEOUT = 0x0404;
        public const int NIN_BALLOONUSERCLICK = 0x0405;

        /// <summary>NOTIFYICONDATAW (Unicode). Kích thước cố định theo bản Vista+.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct NOTIFYICONDATAW
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uID;
            public NIF uFlags;
            public int uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
            public uint dwState;
            public uint dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szInfo;
            public uint uVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string szInfoTitle;
            public NIIF dwInfoFlags;
            public Guid guidItem;
            public IntPtr hBalloonIcon;
        }

        [DllImport(LibrariesDLL.Shell32, CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool Shell_NotifyIconW([In] NIM dwMessage, [In] ref NOTIFYICONDATAW lpdata);

        /// <summary>Lấy biểu tượng nhỏ/lớn từ file exe/dll (dùng làm biểu tượng khay mặc định = biểu tượng ứng dụng).</summary>
        [DllImport(LibrariesDLL.Shell32, CharSet = CharSet.Unicode, EntryPoint = "ExtractIconExW")]
        public static extern uint ExtractIconExW(string lpszFile, int nIconIndex, IntPtr[]? phiconLarge, IntPtr[]? phiconSmall, uint nIcons);
    }

#pragma warning restore SA1307 // Accessible fields should begin with upper-case letter
#pragma warning restore SA1401 // Fields should be private

}
