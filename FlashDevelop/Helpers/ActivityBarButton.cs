using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FlashDevelop.Helpers
{
    /// <summary>
    /// Owner-drawn activity bar icon button styled after VS Code: 48px tall, 40px
    /// wide, a 2px accent strip on the active item's edge, and vector glyphs instead
    /// of text (so there are no font or encoding issues).
    ///
    /// Deliberately plain: no Timer, no animation, and no transparent background.
    /// The earlier animated + Color.Transparent variant crashed the app inside the
    /// WinForms message loop (AccessViolationException in System.Windows.Forms),
    /// so this control stays stateless and paints onto a solid background only.
    /// </summary>
    public class ActivityBarButton : Control
    {
        public enum Glyph
        {
            Explorer,
            Search,
            SourceControl,
            Debug,
            Extensions,
            Settings
        }

        private bool hovered;
        private bool active;

        /// <summary>Which vector glyph to draw.</summary>
        public Glyph Icon { get; set; } = Glyph.Explorer;

        /// <summary>True for the currently selected view: accent strip plus accent-tinted glyph.</summary>
        public bool IsActive
        {
            get => active;
            set
            {
                if (active == value) return;
                active = value;
                Invalidate();
            }
        }

        /// <summary>Glyph colour while idle.</summary>
        public Color IconColor { get; set; } = Color.FromArgb(0xbf, 0xbf, 0xbf);

        /// <summary>Glyph colour while hovered.</summary>
        public Color HoverIconColor { get; set; } = Color.FromArgb(0xff, 0xff, 0xff);

        /// <summary>Accent strip and active glyph colour.</summary>
        public Color AccentColor { get; set; } = Color.FromArgb(0x39, 0x94, 0xBC);

        /// <summary>Wash painted behind the glyph on hover. Color.Empty disables it.</summary>
        public Color HoverBackColor { get; set; } = Color.Empty;

        public ActivityBarButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw,
                     true);
            Dock = DockStyle.Top;
            Height = 48;
            Width = 40;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;

            // Solid background only: never transparent, never dependent on the parent painting.
            g.Clear(BackColor);

            if (hovered && HoverBackColor != Color.Empty)
            {
                using var hover = new SolidBrush(Color.FromArgb(40, HoverBackColor));
                g.FillRectangle(hover, ClientRectangle);
            }

            // VS Code paints a 2px accent bar flush on the left edge of the active view.
            if (active && Width > 0 && Height > 0)
            {
                using var accent = new SolidBrush(AccentColor);
                g.FillRectangle(accent, 0, 0, 2, Height);
            }

            var tint = active ? AccentColor : hovered ? HoverIconColor : IconColor;
            const int size = 22;
            var cx = (Width - size) / 2f;
            var cy = (Height - size) / 2f;

            using var pen = new Pen(tint, 1.6f)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };

            DrawGlyph(g, pen, cx, cy, size);
        }

        private void DrawGlyph(Graphics g, Pen pen, float x, float y, float s)
        {
            switch (Icon)
            {
                case Glyph.Explorer:
                    // Document outline with a folded corner.
                    g.DrawRectangle(pen, x + 2, y + 3, s - 7, s - 5);
                    g.DrawLine(pen, x + s - 8, y + 3, x + s - 3, y + 8);
                    g.DrawLine(pen, x + s - 8, y + 3, x + s - 8, y + 8);
                    g.DrawLine(pen, x + s - 8, y + 8, x + s - 3, y + 8);
                    break;

                case Glyph.Search:
                    // Magnifier: circle plus 45-degree handle.
                    g.DrawEllipse(pen, x + 3, y + 3, s - 10, s - 10);
                    g.DrawLine(pen, x + s - 8, y + s - 8, x + s - 3, y + s - 3);
                    break;

                case Glyph.SourceControl:
                    // Branch: two stacked nodes joined to a third.
                    g.DrawEllipse(pen, x + 2, y + 2, 5, 5);
                    g.DrawEllipse(pen, x + 2, y + s - 8, 5, 5);
                    g.DrawEllipse(pen, x + s - 8, y + s / 2 - 3, 5, 5);
                    g.DrawLine(pen, x + 4.5f, y + 7, x + 4.5f, y + s - 8);
                    g.DrawLine(pen, x + 7, y + s / 2, x + s - 8, y + s / 2);
                    break;

                case Glyph.Debug:
                    // Play triangle inside a run circle.
                    g.DrawEllipse(pen, x + 4, y + 4, s - 9, s - 8);
                    g.DrawLine(pen, x + 8, y + 9, x + s - 7, y + s / 2);
                    g.DrawLine(pen, x + s - 7, y + s / 2, x + 8, y + s - 9);
                    g.DrawLine(pen, x + 8, y + s - 9, x + 8, y + 9);
                    break;

                case Glyph.Extensions:
                    // Four-square grid.
                    float b = (s - 3) / 2f - 1;
                    g.DrawRectangle(pen, x + 2, y + 2, b, b);
                    g.DrawRectangle(pen, x + s - b - 2, y + 2, b, b);
                    g.DrawRectangle(pen, x + 2, y + s - b - 2, b, b);
                    g.DrawRectangle(pen, x + s - b - 2, y + s - b - 2, b, b);
                    break;

                case Glyph.Settings:
                    // Gear approximated by an octagon plus a centre dot.
                    var pts = new PointF[8];
                    var r = s / 2f - 1;
                    var c = new PointF(x + s / 2f, y + s / 2f);
                    for (int i = 0; i < 8; i++)
                    {
                        var a = (float)(Math.PI / 8 + i * Math.PI / 4);
                        pts[i] = new PointF(c.X + r * (float)Math.Cos(a), c.Y + r * (float)Math.Sin(a));
                    }
                    g.DrawPolygon(pen, pts);
                    g.DrawEllipse(pen, c.X - 3, c.Y - 3, 6, 6);
                    break;
            }
        }
    }
}
