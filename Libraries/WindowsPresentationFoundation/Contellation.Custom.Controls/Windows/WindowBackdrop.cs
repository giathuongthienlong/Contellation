using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interops;
using Contellation.Custom.Interops.Unsafes;
using Contellation.Custom.Interops.Win32;
using Contellation.Custom.Structs;
using System.Windows.Interop;

namespace Contellation.Custom.Controls.Windows
{
    /// <summary>
    /// Applies the chosen backdrop effect to the selected window.
    /// </summary>
    public static class WindowBackdrop
    {/// <summary>
     /// Checks whether the selected backdrop type is supported on current platform.
     /// </summary>
     /// <returns><see langword="true"/> if the selected backdrop type is supported on current platform.</returns>
        public static bool IsSupported(WindowBackdropType backdropType)
        {
            return backdropType switch
            {
                WindowBackdropType.Auto => Utilities.IsOSWindows11Insider1OrNewer,
                WindowBackdropType.Tabbed => Utilities.IsOSWindows11Insider1OrNewer,
                WindowBackdropType.Mica => Utilities.IsOSWindows11OrNewer,
                WindowBackdropType.Acrylic => Utilities.IsOSWindows7OrNewer,
                WindowBackdropType.None => true,
                _ => false
            };
        }

        /// <summary>
        /// Applies a backdrop effect to the selected <see cref="System.Windows.Window"/>.
        /// </summary>
        /// <param name="window">The window to which the backdrop effect will be applied.</param>
        /// <param name="backdropType">The type of backdrop effect to apply. Determines the visual appearance of the window's backdrop.</param>
        /// <returns><see langword="true"/> if the operation was successful; otherwise, <see langword="false"/>.</returns>
        public static bool ApplyBackdrop(System.Windows.Window window, WindowBackdropType backdropType)
        {
            if (window is null)
            {
                return false;
            }

            if (window.IsLoaded)
            {
                IntPtr windowHandle = new WindowInteropHelper(window).Handle;

                if (windowHandle == IntPtr.Zero)
                {
                    return false;
                }

                return ApplyBackdrop(windowHandle, backdropType);
            }

            // Đổi tên (CODING_CONVENTIONS: tham số dùng camelCase, không tiền tố _): tham số không dùng "_1" → "e" (không dùng "_" vì thân lambda có "_ = ..." sẽ gán vào tham số).
            window.Loaded += (sender, e) =>
            {
                IntPtr windowHandle =
                    new WindowInteropHelper(sender as System.Windows.Window ?? null)?.Handle ?? IntPtr.Zero;

                if (windowHandle == IntPtr.Zero)
                {
                    return;
                }

                _ = ApplyBackdrop(windowHandle, backdropType);
            };

            return true;
        }

        /// <summary>
        /// Applies backdrop effect to the selected window handle based on the specified backdrop type.
        /// </summary>
        /// <param name="hWnd">The window handle to which the backdrop effect will be applied.</param>
        /// <param name="backdropType">The type of backdrop effect to apply. This determines the visual appearance of the window's backdrop.</param>
        /// <returns><see langword="true"/> if the operation was successful; otherwise, <see langword="false"/>.</returns>
        public static bool ApplyBackdrop(IntPtr hWnd, WindowBackdropType backdropType)
        {
            if (hWnd == IntPtr.Zero)
            {
                return false;
            }

            if (!User32.IsWindow(hWnd))
            {
                return false;
            }

            //if (ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark)
            //{
            //    _ = UnsafeNativeMethods.ApplyWindowDarkMode(hWnd);
            //}
            //else
            //{
            //    _ = UnsafeNativeMethods.RemoveWindowDarkMode(hWnd);
            //}

            _ = UnsafeNativeMethods.RemoveWindowCaption(hWnd);

            // 22H1
            if (Utilities.IsOSWindows11Insider1OrNewer)
            {
                if (backdropType != WindowBackdropType.None)
                {
                    return ApplyLegacyMicaBackdrop(hWnd);
                }

                return false;
            }

            return backdropType switch
            {
                WindowBackdropType.Auto => ApplyDwmwWindowAttrubute(hWnd, Dwmapi.DWMSBT.DWMSBT_AUTO),
                WindowBackdropType.Mica => ApplyDwmwWindowAttrubute(hWnd, Dwmapi.DWMSBT.DWMSBT_MAINWINDOW),
                WindowBackdropType.Acrylic
                    => ApplyDwmwWindowAttrubute(hWnd, Dwmapi.DWMSBT.DWMSBT_TRANSIENTWINDOW),
                WindowBackdropType.Tabbed => ApplyDwmwWindowAttrubute(hWnd, Dwmapi.DWMSBT.DWMSBT_TABBEDWINDOW),
                _ => ApplyDwmwWindowAttrubute(hWnd, Dwmapi.DWMSBT.DWMSBT_DISABLE),
            };
        }

        /// <summary>
        /// Tries to remove backdrop effects if they have been applied to the <see cref="Window"/>.
        /// </summary>
        /// <param name="window">The window from which the effect should be removed.</param>
        public static bool RemoveBackdrop(System.Windows.Window? window)
        {
            if (window is null)
            {
                return false;
            }

            IntPtr windowHandle = new WindowInteropHelper(window).Handle;

            return RemoveBackdrop(windowHandle);
        }

        /// <summary>
        /// Tries to remove all effects if they have been applied to the <c>hWnd</c>.
        /// </summary>
        /// <param name="hWnd">Pointer to the window handle.</param>
        public static bool RemoveBackdrop(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return false;
            }

            _ = RestoreContentBackground(hWnd);

            if (hWnd == IntPtr.Zero)
            {
                return false;
            }

            if (!User32.IsWindow(hWnd))
            {
                return false;
            }

            var pvAttribute = 0; // Disable
            var backdropPvAttribute = (int)Dwmapi.DWMSBT.DWMSBT_DISABLE;

            _ = Dwmapi.DwmSetWindowAttribute(
                hWnd,
                Dwmapi.DWMWINDOWATTRIBUTE.DWMWA_MICA_EFFECT,
                ref pvAttribute,
                Marshal.SizeOf(typeof(int))
            );

            _ = Dwmapi.DwmSetWindowAttribute(
                hWnd,
                Dwmapi.DWMWINDOWATTRIBUTE.DWMWA_SYSTEMBACKDROP_TYPE,
                ref backdropPvAttribute,
                Marshal.SizeOf(typeof(int))
            );

            return true;
        }

        /// <summary>
        /// Tries to remove background from <see cref="Window"/> and it's composition area.
        /// </summary>
        /// <param name="window">Window to manipulate.</param>
        /// <returns><see langword="true"/> if operation was successful.</returns>
        public static bool RemoveBackground(System.Windows.Window? window)
        {
            if (window is null)
            {
                return false;
            }

            // Remove background from visual root
            window.SetCurrentValue(System.Windows.Controls.Control.BackgroundProperty, Brushes.Transparent);

            IntPtr windowHandle = new WindowInteropHelper(window).Handle;

            if (windowHandle == IntPtr.Zero)
            {
                return false;
            }

            var windowSource = HwndSource.FromHwnd(windowHandle);

            // Remove background from client area
            if (windowSource?.Handle != IntPtr.Zero && windowSource?.CompositionTarget != null)
            {
                windowSource.CompositionTarget.BackgroundColor = Colors.Transparent;
            }

            return true;
        }

        private static bool ApplyDwmwWindowAttrubute(IntPtr hWnd, Dwmapi.DWMSBT dwmSbt)
        {
            if (hWnd == IntPtr.Zero)
            {
                return false;
            }

            if (!User32.IsWindow(hWnd))
            {
                return false;
            }

            var backdropPvAttribute = (int)dwmSbt;

            var dwmApiResult = Dwmapi.DwmSetWindowAttribute(
                hWnd,
                Dwmapi.DWMWINDOWATTRIBUTE.DWMWA_SYSTEMBACKDROP_TYPE,
                ref backdropPvAttribute,
                Marshal.SizeOf(typeof(int))
            );

            return dwmApiResult == HRESULT.S_OK;
        }

        private static bool ApplyLegacyMicaBackdrop(IntPtr hWnd)
        {
            var backdropPvAttribute = 1; // Enable

            // TODO: Validate HRESULT
            var dwmApiResult = Dwmapi.DwmSetWindowAttribute(
                hWnd,
                Dwmapi.DWMWINDOWATTRIBUTE.DWMWA_MICA_EFFECT,
                ref backdropPvAttribute,
                Marshal.SizeOf(typeof(int))
            );

            return dwmApiResult == HRESULT.S_OK;
        }

        /*private static bool ApplyLegacyAcrylicBackdrop(IntPtr hWnd)
        {
            throw new NotImplementedException();
        }*/

        private static bool RestoreContentBackground(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
            {
                return false;
            }

            if (!User32.IsWindow(hWnd))
            {
                return false;
            }

            var windowSource = HwndSource.FromHwnd(hWnd);

            // Restore client area background
            if (windowSource?.Handle != IntPtr.Zero && windowSource?.CompositionTarget != null)
            {
                windowSource.CompositionTarget.BackgroundColor = SystemColors.WindowColor;
            }

            if (windowSource?.RootVisual is System.Windows.Window window)
            {
                // Đổi (pt56u - bảng màu chuẩn): trước đây đọc window.Resources["ApplicationBackgroundBrush"] - indexer chỉ tìm trong
                // Resources của chính cửa sổ và khoá này không tồn tại, nên Background bị gán null. Nay gắn tham chiếu động tới khoá chuẩn
                // C_WindowBackgroundBrush: tìm được ở cấp Application và tự đổi khi đổi chủ đề/màu tuỳ biến.
                window.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty,
                    Contellation.Custom.Themes.ColorKeys.BrushKey(Contellation.Custom.Themes.ColorKeys.WindowBackground));
            }

            return true;
        }

        //private static SolidColorBrush GetFallbackBackgroundBrush()
        //{
        //    return ApplicationThemeManager.GetAppTheme() switch
        //    {
        //        ApplicationTheme.HighContrast
        //            => ApplicationThemeManager.GetSystemTheme() switch
        //            {
        //                SystemTheme.HC1 => new SolidColorBrush(Color.FromArgb(0xFF, 0x2D, 0x32, 0x36)),
        //                SystemTheme.HC2 => new SolidColorBrush(Color.FromArgb(0xFF, 0x00, 0x00, 0x00)),
        //                SystemTheme.HCBlack => new SolidColorBrush(Color.FromArgb(0xFF, 0x20, 0x20, 0x20)),
        //                SystemTheme.HCWhite => new SolidColorBrush(Color.FromArgb(0xFF, 0x20, 0x20, 0x20)),
        //                _ => new SolidColorBrush(Color.FromArgb(0xFF, 0xFF, 0xFA, 0xEF)),
        //            },
        //        ApplicationTheme.Dark => new SolidColorBrush(Color.FromArgb(0xFF, 0x20, 0x20, 0x20)),
        //        ApplicationTheme.Light => new SolidColorBrush(Color.FromArgb(0xFF, 0xFA, 0xFA, 0xFA)),
        //        _ => new SolidColorBrush(Color.FromArgb(0xFF, 0xFA, 0xFA, 0xFA))
        //    };
        //}
    }
}
