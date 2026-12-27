using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using PluginCore;

namespace WeifenLuo.WinFormsUI.Docking
{
    internal enum FluentGlyph
    {
        Close,
        Pin,
        Unpin,
        Options,
        Overflow,
        Search
    }

    internal static class FluentDrawHelper
    {
        public static int ClampRadius(int width, int height, int radius)
        {
            if (radius <= 0 || width <= 0 || height <= 0) return 0;
            int half = Math.Min(width, height) / 2;
            return Math.Min(radius, half);
        }

        public static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0) return path;

            radius = ClampRadius(rect.Width, rect.Height, radius);
            if (radius <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            int diameter = radius * 2;
            var arc = new Rectangle(rect.X, rect.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.X;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static GraphicsPath CreateTopRoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            if (rect.Width <= 0 || rect.Height <= 0) return path;

            radius = ClampRadius(rect.Width, rect.Height, radius);
            if (radius <= 0)
            {
                path.AddPolygon(new[]
                {
                    new Point(rect.Left, rect.Top),
                    new Point(rect.Right, rect.Top),
                    new Point(rect.Right, rect.Bottom),
                    new Point(rect.Left, rect.Bottom)
                });
                return path;
            }

            int diameter = radius * 2;
            var arc = new Rectangle(rect.X, rect.Y, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            path.AddLine(rect.Right, rect.Top + radius, rect.Right, rect.Bottom);
            path.AddLine(rect.Right, rect.Bottom, rect.Left, rect.Bottom);
            path.AddLine(rect.Left, rect.Bottom, rect.Left, rect.Top + radius);
            path.CloseFigure();
            return path;
        }

        public static void DrawGlyph(Graphics g, FluentGlyph glyph, Rectangle bounds, Color color, float strokeWidth = 1.25f)
        {
            if (g is null || bounds.Width <= 0 || bounds.Height <= 0 || color.A == 0) return;

            var oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                using var pen = new Pen(color, strokeWidth)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };

                float padding = Math.Max(1f, Math.Min(bounds.Width, bounds.Height) * 0.18f);
                float left = bounds.Left + padding;
                float top = bounds.Top + padding;
                float right = bounds.Right - padding;
                float bottom = bounds.Bottom - padding;
                float midX = (left + right) / 2f;
                float midY = (top + bottom) / 2f;

                switch (glyph)
                {
                    case FluentGlyph.Close:
                        g.DrawLine(pen, left, top, right, bottom);
                        g.DrawLine(pen, right, top, left, bottom);
                        break;

                    case FluentGlyph.Pin:
                        g.DrawLine(pen, left + (right - left) * 0.32f, top, right - (right - left) * 0.32f, top);
                        g.DrawLine(pen, left + (right - left) * 0.22f, top + 1f, left + (right - left) * 0.28f, midY);
                        g.DrawLine(pen, right - (right - left) * 0.22f, top + 1f, right - (right - left) * 0.28f, midY);
                        g.DrawLine(pen, left + (right - left) * 0.28f, midY, right - (right - left) * 0.28f, midY);
                        g.DrawLine(pen, midX, midY, midX, bottom);
                        break;

                    case FluentGlyph.Unpin:
                        g.DrawLine(pen, left + (right - left) * 0.32f, top, right - (right - left) * 0.32f, top);
                        g.DrawLine(pen, left + (right - left) * 0.22f, top + 1f, left + (right - left) * 0.28f, midY);
                        g.DrawLine(pen, right - (right - left) * 0.22f, top + 1f, right - (right - left) * 0.28f, midY);
                        g.DrawLine(pen, left + (right - left) * 0.28f, midY, right - (right - left) * 0.28f, midY);
                        g.DrawLine(pen, midX, midY, midX, bottom);
                        g.DrawLine(pen, left, bottom, right, top);
                        break;

                    case FluentGlyph.Options:
                        g.DrawLine(pen, left, midY, right, midY);
                        g.DrawLine(pen, midX - 2f, midY - 2.5f, midX + 2f, midY - 2.5f);
                        g.DrawLine(pen, midX - 2f, midY + 2.5f, midX + 2f, midY + 2.5f);
                        break;

                    case FluentGlyph.Overflow:
                        float dot = Math.Max(1.5f, strokeWidth);
                        g.DrawEllipse(pen, left, midY - dot / 2f, dot, dot);
                        g.DrawEllipse(pen, midX - dot / 2f, midY - dot / 2f, dot, dot);
                        g.DrawEllipse(pen, right - dot, midY - dot / 2f, dot, dot);
                        break;

                    case FluentGlyph.Search:
                        float radius = Math.Min(right - left, bottom - top) * 0.32f;
                        float cx = midX - radius * 0.25f;
                        float cy = midY - radius * 0.25f;
                        g.DrawEllipse(pen, cx - radius, cy - radius, radius * 2f, radius * 2f);
                        g.DrawLine(pen, cx + radius * 0.72f, cy + radius * 0.72f, right, bottom);
                        break;
                }
            }
            finally
            {
                g.SmoothingMode = oldSmoothing;
            }
        }

        public static int GetThemeInt(string key, int defaultValue)
        {
            try
            {
                var mainForm = PluginBase.MainForm;
                if (mainForm is null) return defaultValue;
                var value = mainForm.GetThemeValue(key);
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    return parsed;
                }
            }
            catch
            {
                // Theme may not be loaded yet.
            }
            return defaultValue;
        }
    }
}
