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
        /// Enable the dark title bar for the given form's window. Safe to call
        /// before the handle exists (no-op) and on older Windows (no-op).
        /// </summary>
        public static void ApplyDarkTitleBar(Form form)
        {
            try
            {
                if (form is null) return;
                if (!form.IsHandleCreated)
                {
                    form.HandleCreated += (s, e) => ApplyDarkTitleBar(form);
                    return;
                }
                IntPtr hwnd = form.Handle;
                int value = 1;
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