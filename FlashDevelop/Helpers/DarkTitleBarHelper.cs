using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FlashDevelop.Helpers
{
    /// <summary>
    /// Applies the dark title bar mode (DWMWA_USE_IMMERSIVE_DARK_MODE) to a window
    /// on Windows 10 20H1+ / Windows 11 so the non-client title bar matches the
    /// dark UI theme. net48 WinForms does not do this automatically.
    /// </summary>
    public static class DarkTitleBarHelper
    {
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19; // pre-20H1 builds

        [DllImport("dwmapi.dll", PreserveSig = true)]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        /// <summary>
        /// Apply dark or light title bar mode for the given form's window so the
        /// non-client title bar matches the current UI theme. Safe to call before
        /// the handle exists (no-op) and on older Windows (no-op).
        /// </summary>
        /// <param name="form">The form whose title bar should be styled.</param>
        /// <param name="isDark">True for a dark title bar, false for a light one.</param>
        public static void ApplyDarkTitleBar(Form form, bool isDark = true)
        {
            try
            {
                if (form is null) return;
                if (!form.IsHandleCreated)
                {
                    form.HandleCreated += (s, e) => ApplyDarkTitleBar(form, isDark);
                    return;
                }
                IntPtr hwnd = form.Handle;
                int value = isDark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
                {
                    // Fall back to attribute 19 for Windows 10 versions before 20H1
                    DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref value, sizeof(int));
                }
            }
            catch
            {
                // Never let title bar styling crash the app
            }
        }
    }
}