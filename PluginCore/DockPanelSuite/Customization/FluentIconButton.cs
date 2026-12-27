using System;
using System.Drawing;
using System.Windows.Forms;
using PluginCore;
using PluginCore.Helpers;

namespace WeifenLuo.WinFormsUI.Docking
{
    /// <summary>
    /// Lightweight vector-glyph button used by document tabs and tool window captions.
    /// Paints crisp glyphs at any DPI without bitmap resources, timers or transparent backgrounds.
    /// </summary>
    internal class FluentIconButton : Control
    {
        FluentGlyph glyph;
        bool mouseOver;
        readonly bool closeStyle;

        public FluentIconButton(FluentGlyph glyph, bool closeStyle = false)
        {
            this.glyph = glyph;
            this.closeStyle = closeStyle;
            SetStyle(ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            BackColor = Color.FromArgb(0x1E, 0x1E, 0x1E);
            ForeColor = Color.FromArgb(0xA6, 0xA6, 0xA6);
            Size = ScaleHelper.Scale(new Size(22, 22));
        }

        public FluentGlyph Glyph
        {
            get => glyph;
            set
            {
                if (glyph == value) return;
                glyph = value;
                Invalidate();
            }
        }

        /// <summary>
        /// Re-evaluates hover state; called by the parent strip/caption on refresh.
        /// </summary>
        public void RefreshChanges()
        {
            if (IsDisposed) return;
            bool over = ClientRectangle.Contains(PointToClient(Control.MousePosition));
            if (over != mouseOver)
            {
                mouseOver = over;
                Invalidate();
            }
            else
            {
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!mouseOver)
            {
                mouseOver = true;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool over = ClientRectangle.Contains(e.X, e.Y);
            if (over != mouseOver)
            {
                mouseOver = over;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (mouseOver)
            {
                mouseOver = false;
                Invalidate();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        static Color ResolveHoverColor()
        {
            try
            {
                var mainForm = PluginBase.MainForm;
                if (mainForm != null)
                {
                    Color color = mainForm.GetThemeColor("VSCodeDockPaneCaption.ButtonHoverBackColor");
                    if (color != Color.Empty) return color;
                    color = mainForm.GetThemeColor("ToolStripItem.HoverBackColor");
                    if (color != Color.Empty) return color;
                }
            }
            catch
            {
                // Theme not loaded yet.
            }
            return Color.FromArgb(0x2E, 0x2E, 0x2E);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            // Paint an opaque surface matching the parent strip/caption.
            Color surface = BackColor;
            if (surface.A == 0) surface = Color.FromArgb(0x1E, 0x1E, 0x1E);
            using (var bgBrush = new SolidBrush(surface))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
            }

            int corner = Math.Min(FluentDrawHelper.GetThemeInt("Layout.CornerRadius", 6), 4);
            int radius = corner <= 0 ? 0 : ScaleHelper.Scale(corner);
            bool hot = mouseOver && Enabled;
            if (hot)
            {
                Color hover = closeStyle ? Color.FromArgb(0xFF, 0xC4, 0x2B, 0x1C) : ResolveHoverColor();
                Rectangle hoverRect = new Rectangle(1, 1, Math.Max(0, Width - 2), Math.Max(0, Height - 2));
                using var path = FluentDrawHelper.CreateRoundedRect(hoverRect, radius);
                using var brush = new SolidBrush(hover);
                g.FillPath(brush, path);
            }

            Color iconColor;
            if (!Enabled) iconColor = Color.FromArgb(0x6E, 0x6E, 0x6E);
            else if (hot && closeStyle) iconColor = Color.White;
            else iconColor = ForeColor;

            float stroke = Math.Max(1f, (float)(ScaleHelper.GetScale() * 1.25));
            FluentDrawHelper.DrawGlyph(g, glyph, ClientRectangle, iconColor, stroke);
        }
    }
}
