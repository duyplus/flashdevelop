using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FlashDevelop.Helpers
{
    /// <summary>
    /// Forces WinForms to re-layout and re-render when the main form is moved
    /// to a monitor with a different DPI scale. With PerMonitorV2, Windows sends
    /// WM_DPICHANGED but net48 WinForms does not re-run layout automatically,
    /// so controls can stay sized for the old DPI (blurry or clipped UI).
    /// </summary>
    public class DpiRelayoutHelper : NativeWindow
    {
        readonly Form targetForm;

        public DpiRelayoutHelper(Form form)
        {
            targetForm = form ?? throw new ArgumentNullException(nameof(form));
            if (!targetForm.IsHandleCreated)
                throw new InvalidOperationException("Form handle must be created first.");
            AssignHandle(targetForm.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_DPICHANGED = 0x02E0;
            if (m.Msg == WM_DPICHANGED)
            {
                // The default window proc applies the recommended bounds from
                // lParam; let it run first, then re-run layout and repaint.
                base.WndProc(ref m);
                targetForm.SuspendLayout();
                targetForm.ResumeLayout(true);
                targetForm.Invalidate(true);
            }
            else
            {
                base.WndProc(ref m);
            }
        }
    }
}