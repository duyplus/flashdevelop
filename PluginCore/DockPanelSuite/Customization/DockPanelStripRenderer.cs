using System.Drawing;
using System.Drawing.Drawing2D;
using PluginCore;
using PluginCore.Helpers;

namespace System.Windows.Forms
{
    #region DockDrawHelper

    public class DockDrawHelper
    {
        public static readonly Color ColorSubmenuBG = Color.FromArgb(255, 240, 240, 240);
        public static readonly Color ColorSelectedBG_Blue = Color.FromArgb(255, 186, 228, 246);
        public static readonly Color ColorSelectedBG_Header_Blue = Color.FromArgb(255, 146, 202, 230);
        public static readonly Color ColorSelectedBG_White = Color.FromArgb(255, 241, 248, 251);
        public static readonly Color ColorSelectedBG_Border = Color.FromArgb(255, 125, 162, 206);
        public static readonly Color ColorCheckBG = Color.FromArgb(255, 206, 237, 250);

        // VSCode-style flat hover/selected colors (dark theme default)
        public static readonly Color ColorFlatHoverBG = Color.FromArgb(255, 60, 60, 62);
        public static readonly Color ColorFlatSelectedBG = Color.FromArgb(255, 60, 60, 62);
        public static readonly Color ColorFlatActiveBG = Color.FromArgb(255, 40, 40, 42);
        public static readonly Color ColorFlatSeparator = Color.FromArgb(255, 60, 60, 62);
        public static readonly Color ColorFlatBorder = Color.FromArgb(255, 50, 50, 52);

        /// <summary>
        /// 
        /// </summary>
        public static void DrawRoundedRectangle(Graphics graphics, int xAxis, int yAxis, int width, int height, int diameter, Color color)
        {
            int radius = diameter / 2;
            Pen pen = new Pen(color);
            RectangleF BaseRect = new RectangleF(xAxis, yAxis, width, height);
            RectangleF ArcRect = new RectangleF(BaseRect.Location, new SizeF(diameter, diameter));
            graphics.DrawArc(pen, ArcRect, 180, 90);
            graphics.DrawLine(pen, xAxis + radius, yAxis, xAxis + width - radius, yAxis);
            ArcRect.X = BaseRect.Right - diameter;
            graphics.DrawArc(pen, ArcRect, 270, 90);
            graphics.DrawLine(pen, xAxis + width, yAxis + radius, xAxis + width, yAxis + height - radius);
            ArcRect.Y = BaseRect.Bottom - diameter;
            graphics.DrawArc(pen, ArcRect, 0, 90);
            graphics.DrawLine(pen, xAxis + radius, yAxis + height, xAxis + width - radius, yAxis + height);
            ArcRect.X = BaseRect.Left;
            graphics.DrawArc(pen, ArcRect, 90, 90);
            graphics.DrawLine(pen, xAxis, yAxis + radius, xAxis, yAxis + height - radius);
        }

    } 

    #endregion

    public class DockPanelStripRenderer : ToolStripRenderer
    {
        private readonly bool useTheme;
        private ToolStrip toolStrip;
        private readonly bool drawBottomBorder;
        private readonly ProfessionalColorTable colorTable;
        private static ToolStripRenderer renderer;

        /// <summary>
        /// Default accent used for active/selected indicators (left stripes, top lines)
        /// when the theme does not define its own accent color.
        /// </summary>
        public static readonly Color DefaultAccentColor = Color.FromArgb(255, 0, 122, 204);

        /// <summary>
        /// Resolves the theme accent color with a fallback chain:
        /// specific key first, then generic accent keys the themes already define
        /// (AccentColor, StatusStrip.BackColor, TabStripColor), then the default blue.
        /// </summary>
        public static Color GetAccentColor(string specificKey = null)
        {
            try
            {
                if (specificKey != null)
                {
                    var specific = PluginBase.MainForm.GetThemeColor(specificKey);
                    if (specific != Color.Empty) return specific;
                }
                foreach (var key in new[] { "AccentColor", "ToolStripItem.ActiveAccentColor", "StatusStrip.BackColor", "VSCodeDockPaneStrip.TabStripColor" })
                {
                    var color = PluginBase.MainForm.GetThemeColor(key);
                    if (color != Color.Empty) return color;
                }
            }
            catch { /* theme not ready */ }
            return DefaultAccentColor;
        }

        public DockPanelStripRenderer() : this(true) {}
        public DockPanelStripRenderer(bool drawBottomBorder) : this(drawBottomBorder, true) {}
        public DockPanelStripRenderer(bool drawBottomBorder, bool useTheme)
        {
            this.useTheme = useTheme;
            this.drawBottomBorder = drawBottomBorder;
            this.colorTable = new ProfessionalColorTable();
            UiRenderMode renderMode = PluginBase.Settings.RenderMode;
            if (renderMode == UiRenderMode.System) renderer = new ToolStripSystemRenderer();
            else renderer = new ToolStripProfessionalRenderer(this.colorTable);
        }

        private Color GetThemeColor(string id)
        {
            if (!useTheme) return Color.Empty;
            return PluginBase.MainForm.GetThemeColor(id);
        }

        protected override void Initialize(ToolStrip toolStrip)
        {
            this.toolStrip = toolStrip;
            this.toolStrip.ImageScalingSize = ScaleHelper.Scale(new Size(16, 16));
            this.toolStrip.Paint += this.OnToolStripPaint;
            base.Initialize(toolStrip);
        }

        protected override void InitializeItem(ToolStripItem item)
        {
            base.InitializeItem(item);
            // Set default blank image to look ok in high dpi
            if (item.Image is null && item.IsOnDropDown)
            {
                item.Image = PluginBase.MainForm.FindImage("-1", false);
            }
            if (item is ToolStripButton)
            {
                double scale = ScaleHelper.GetScale();
                if (scale >= 1.5)
                {
                    item.Padding = new Padding(4, 2, 4, 2);
                }
                else if (scale >= 1.2)
                {
                    item.Padding = new Padding(2, 1, 2, 1);
                }
                else if (renderer is ToolStripSystemRenderer && PlatformHelper.IsRunningOnWindows())
                {
                    item.Padding = new Padding(2, 2, 2, 2);
                }
            }
            else if (item is ToolStripComboBoxEx comboBox)
            {
                comboBox.Margin = new Padding(2, 0, 2, 0);
                comboBox.FlatCombo.UseTheme = useTheme;
            }
        }

        private void OnToolStripPaint(object sender, PaintEventArgs e)
        {
            Color tborder = GetThemeColor("ToolStripTextBoxControl.BorderColor");
            foreach (ToolStripItem item in this.toolStrip.Items)
            {
                if (item is ToolStripTextBox textBox)
                {
                    if (tborder != Color.Empty)
                    {
                        Size size = textBox.TextBox.Size;
                        Point location = textBox.TextBox.Location;
                        if (textBox.BorderStyle != BorderStyle.None)
                        {
                            textBox.Margin = new Padding(2, 1, 2, 1);
                            textBox.BorderStyle = BorderStyle.None;
                        }
                        e.Graphics.FillRectangle(new SolidBrush(textBox.BackColor), location.X - 2, location.Y - 3, size.Width + 2, size.Height + 6);
                        e.Graphics.DrawRectangle(new Pen(tborder), location.X - 2, location.Y - 3, size.Width + 2, size.Height + 6);
                    }
                    else if (textBox.BorderStyle != BorderStyle.Fixed3D) // Reset
                    {
                        textBox.Margin = new Padding(0);
                        textBox.BorderStyle = BorderStyle.Fixed3D;
                    }
                }
            }
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is StatusStrip) return;
            if (e.ToolStrip is ToolStripDropDownMenu)
            {
                Color back2 = GetThemeColor("ToolStripMenu.BackColor");
                if (back2 != Color.Empty)
                {
                    e.Graphics.FillRectangle(new SolidBrush(back2), e.AffectedBounds.Top, e.AffectedBounds.Left, e.AffectedBounds.Width, e.AffectedBounds.Height);
                    return;
                }
            }
            // VSCode-style: flat background, no gradient.
            // Prefer per-strip theme keys (MenuStrip.BackColor, ToolStrip.BackColor),
            // then the control's own BackColor (set by ThemeManager.WalkControls).
            // VSCode-style: flat background, no gradient.
            // MenuStrip and ToolStrip use the same dark chrome as VSCode's title area
            // (one shade lighter than the editor) so the menu bar never stays light.
            Color flatBg;
            if (e.ToolStrip is MenuStrip)
            {
                flatBg = GetThemeColor("MenuStrip.BackColor");
                if (flatBg == Color.Empty) flatBg = GetThemeColor("ToolStrip.BackColor");
            }
            else flatBg = GetThemeColor("ToolStrip.BackColor");
            if (flatBg == Color.Empty && e.ToolStrip.BackColor != Color.Empty)
            {
                // Only trust the control BackColor if it isn't the default system color
                flatBg = e.ToolStrip.BackColor != SystemColors.Control && e.ToolStrip.BackColor != SystemColors.ControlLight
                    ? e.ToolStrip.BackColor
                    : Color.Empty;
            }
            if (flatBg != Color.Empty)
            {
                e.Graphics.FillRectangle(new SolidBrush(flatBg), e.AffectedBounds);
            }
            else
            {
                ToolStripRenderEventArgs ea = new ToolStripRenderEventArgs(e.Graphics, e.ToolStrip, new Rectangle(-10, -3, e.AffectedBounds.Width + 20, e.AffectedBounds.Height + 6), e.BackColor);
                renderer.DrawToolStripBackground(ea);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is StatusStrip)
            {
                // VSCode-style: thin single separator line at top of status bar
                Color borderTop = GetThemeColor("StatusStrip.BorderColor");
                if (borderTop == Color.Empty) borderTop = GetThemeColor("ToolStrip.BorderColor");
                if (borderTop == Color.Empty) borderTop = DockDrawHelper.ColorFlatBorder;
                e.Graphics.DrawLine(new Pen(borderTop), 0, 0, e.ToolStrip.Width, 0);
            }
            else if (e.ToolStrip is ToolStripDropDownMenu)
            {
                Color back2 = GetThemeColor("ToolStripMenu.BorderColor");
                if (renderer is ToolStripProfessionalRenderer && back2 != Color.Empty)
                {
                    e.Graphics.DrawRectangle(new Pen(back2), e.AffectedBounds.Top, e.AffectedBounds.Left, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
                }
                else renderer.DrawToolStripBorder(e);
                if (renderer is ToolStripProfessionalRenderer && e.ConnectedArea.Width > 0)
                {
                    Color back = GetThemeColor("ToolStripMenu.SeparatorColor");
                    e.Graphics.DrawLine(back == Color.Empty ? SystemPens.ControlLight : new Pen(back), e.ConnectedArea.Left, e.ConnectedArea.Top, e.ConnectedArea.Right - 1, e.ConnectedArea.Top);
                }
            }
            else if (this.drawBottomBorder)
            {
                // VSCode-style: subtle bottom border for toolbar/menu
                Rectangle r = e.AffectedBounds;
                Color borderBottom = GetThemeColor("ToolStrip.BorderColor");
                if (borderBottom == Color.Empty) borderBottom = DockDrawHelper.ColorFlatBorder;
                e.Graphics.DrawLine(new Pen(borderBottom), r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            if (renderer is ToolStripSystemRenderer)
            {
                if (e.ToolStrip is ToolStripDropDownMenu) renderer.DrawSeparator(e);
                else
                {
                    int middle = e.Item.ContentRectangle.Left + e.Item.ContentRectangle.Width / 2;
                    e.Graphics.DrawLine(SystemPens.ControlDark, middle - 1, e.Item.ContentRectangle.Top + 1, middle - 1, e.Item.ContentRectangle.Bottom - 2);
                    e.Graphics.DrawLine(SystemPens.ControlLightLight, middle, e.Item.ContentRectangle.Top + 1, middle, e.Item.ContentRectangle.Bottom - 2);
                }
            }
            else if (e.Item is ToolStripSeparator && e.Vertical)
            {
                // VSCode-style: thin single line separator
                Color dark = GetThemeColor("ToolStrip.3dDarkColor");
                Color light = GetThemeColor("ToolStrip.3dLightColor");
                Color sepColor = GetThemeColor("ToolStripSeparator.ForeColor");
                if (sepColor != Color.Empty)
                {
                    int middle = e.Item.ContentRectangle.Left + e.Item.ContentRectangle.Width / 2;
                    e.Graphics.DrawLine(new Pen(sepColor), middle, e.Item.ContentRectangle.Top + 4, middle, e.Item.ContentRectangle.Bottom - 4);
                }
                else if (dark != Color.Empty && light != Color.Empty)
                {
                    Pen pen = new Pen(dark);
                    int middle = e.Item.ContentRectangle.Left + e.Item.ContentRectangle.Width / 2;
                    e.Graphics.DrawLine(pen, middle, e.Item.ContentRectangle.Top + 4, middle, e.Item.ContentRectangle.Bottom - 4);
                    pen.Dispose();
                }
                else renderer.DrawSeparator(e);
            }
            else
            {
                Color sepFore = GetThemeColor("ToolStripSeparator.ForeColor");
                if (sepFore != Color.Empty)
                {
                    Pen pen2 = new Pen(sepFore);
                    int middle = e.Item.ContentRectangle.Top + e.Item.ContentRectangle.Height / 2;
                    e.Graphics.DrawLine(pen2, ScaleHelper.Scale(16) + 16, middle, e.Item.ContentRectangle.Right - 6, middle);
                    pen2.Dispose();
                }
                else renderer.DrawSeparator(e);
            }
        }

        protected override void OnRenderGrip(ToolStripGripRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                if (e.GripStyle == ToolStripGripStyle.Hidden) return;
                Color fore = GetThemeColor("ToolStrip.3dLightColor");
                using (Brush lightBrush = new SolidBrush(fore == Color.Empty ? this.colorTable.GripLight : fore))
                {
                    Rectangle r = new Rectangle(e.GripBounds.Left, e.GripBounds.Top + 6, 2, 2);
                    for (int i = 0; i < e.GripBounds.Height - 11; i += 4)
                    {
                        e.Graphics.FillRectangle(lightBrush, r);
                        r.Offset(0, 4);
                    }
                }
                Color back = GetThemeColor("ToolStrip.3dDarkColor");
                using Brush darkBrush = new SolidBrush(back == Color.Empty ? this.colorTable.GripDark : back);
                {
                    Rectangle r = new Rectangle(e.GripBounds.Left - 1, e.GripBounds.Top + 5, 2, 2);
                    for (int i = 0; i < e.GripBounds.Height - 11; i += 4)
                    {
                        e.Graphics.FillRectangle(darkBrush, r);
                        r.Offset(0, 4);
                    }
                }
            }
            else if (PlatformHelper.IsRunningOnWindows())
            {
                if (e.GripStyle == ToolStripGripStyle.Hidden) return;
                using (Brush lightBrush = new SolidBrush(this.colorTable.GripLight))
                {
                    Rectangle r = new Rectangle(e.GripBounds.Left, e.GripBounds.Top + 8, 2, 2);
                    for (int i = 0; i < e.GripBounds.Height - 11; i += 4)
                    {
                        e.Graphics.FillRectangle(lightBrush, r);
                        r.Offset(0, 4);
                    }
                }

                using Brush darkBrush = new SolidBrush(this.colorTable.GripDark);
                {
                    Rectangle r = new Rectangle(e.GripBounds.Left - 1, e.GripBounds.Top + 7, 2, 2);
                    for (int i = 0; i < e.GripBounds.Height - 11; i += 4)
                    {
                        e.Graphics.FillRectangle(darkBrush, r);
                        r.Offset(0, 4);
                    }
                }
            }
            else renderer.DrawGrip(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                Color text = GetThemeColor("ToolStripItem.ForeColor");
                Color back = GetThemeColor("ToolStripItem.BackColor");
                Color border = GetThemeColor("ToolStripItem.BorderColor");
                if (e.Item.Enabled)
                {
                    if (!e.Item.IsOnDropDown && e.Item.Selected)
                    {
                        // VSCode-style flat hover: no gradient, no rounded rect
                        Rectangle rect = new Rectangle(0, 0, e.Item.Width, e.Item.Height);
                        Color hover = back == Color.Empty ? DockDrawHelper.ColorFlatHoverBG : back;
                        e.Graphics.FillRectangle(new SolidBrush(hover), rect);
                        if (text != Color.Empty) e.Item.ForeColor = text;
                    }
                    else if (e.Item.IsOnDropDown && e.Item.Selected)
                    {
                        Rectangle rect = new Rectangle(3, 1, e.Item.Width - 4, e.Item.Height - 2);
                        Color hover = back == Color.Empty ? DockDrawHelper.ColorFlatHoverBG : back;
                        e.Graphics.FillRectangle(new SolidBrush(hover), rect);
                        e.Item.ForeColor = text;
                    }
                    if (((ToolStripMenuItem)e.Item).DropDown.Visible && !e.Item.IsOnDropDown)
                    {
                        Color back2 = GetThemeColor("ToolStripMenu.TitleBackColor");
                        Color border2 = GetThemeColor("ToolStripMenu.TitleBorderColor");
                        if (back2 != Color.Empty && border2 != Color.Empty)
                        {
                            e.Graphics.FillRectangle(new SolidBrush(back2), new Rectangle(0, 0, e.Item.Width, e.Item.Height));
                            e.Graphics.DrawRectangle(new Pen(border2), 0, 0, e.Item.Width - 1, e.Item.Height);
                        }
                        else renderer.DrawMenuItemBackground(e);
                    }
                }
            }
            else renderer.DrawMenuItemBackground(e);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                bool isOver = false;
                Color back = GetThemeColor("ToolStripItem.BackColor");
                Color border = GetThemeColor("ToolStripItem.BorderColor");
                Color active = GetThemeColor("ToolStripMenu.DropDownBorderColor");
                if (e.Item is ToolStripButton)
                {
                    ToolStripButton button = e.Item as ToolStripButton;
                    Rectangle bBounds = button.Owner.RectangleToScreen(button.Bounds);
                    isOver = bBounds.Contains(Control.MousePosition);
                }
                if (e.Item.Selected || ((ToolStripButton)e.Item).Checked || (isOver && e.Item.Enabled))
                {
                    // VSCode-style flat hover: no gradient, no rounded rect
                    Rectangle rect = new Rectangle(0, 0, e.Item.Width, e.Item.Height);
                    Color hover = back;
                    if (hover == Color.Empty)
                    {
                        // Prefer theme hover colors so toolbars match the 2026 design system
                        hover = GetThemeColor("ToolStripItem.HoverBackColor");
                        if (hover == Color.Empty) hover = GetThemeColor("Button.HoverBackColor");
                        if (hover == Color.Empty) hover = DockDrawHelper.ColorFlatHoverBG;
                    }
                    e.Graphics.FillRectangle(new SolidBrush(hover), rect);
                    // subtle left accent for active/checked toolbar buttons
                    if (((ToolStripButton)e.Item).Checked)
                    {
                        Color accent = GetAccentColor("ToolStripItem.ActiveAccentColor");
                        e.Graphics.FillRectangle(new SolidBrush(accent), 0, 0, 2, e.Item.Height);
                    }
                }
                if (e.Item.Pressed)
                {
                    Rectangle rect = new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2);
                    Color pressed = back;
                    if (pressed == Color.Empty)
                    {
                        pressed = GetThemeColor("ToolStripItem.PressedBackColor");
                        if (pressed == Color.Empty) pressed = GetThemeColor("Button.PressedBackColor");
                        if (pressed == Color.Empty) pressed = DockDrawHelper.ColorFlatActiveBG;
                    }
                    e.Graphics.FillRectangle(new SolidBrush(pressed), rect);
                    Color accent = GetAccentColor("ToolStripItem.ActiveAccentColor");
                    Rectangle rect2 = new Rectangle(rect.Left - 1, rect.Top - 1, rect.Width + 1, rect.Height + 1);
                    e.Graphics.DrawRectangle(new Pen(accent), rect2);
                }
            }
            else renderer.DrawButtonBackground(e);
        }

        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                Color back = GetThemeColor("ToolStripItem.BackColor");
                Color border = GetThemeColor("ToolStripItem.BorderColor");
                if (e.Item.Selected)
                {
                    // VSCode-style flat hover
                    Rectangle rectBack = new Rectangle(1, 1, e.Item.Width - 2, e.Item.Height - 2);
                    Color hover = back == Color.Empty ? DockDrawHelper.ColorFlatHoverBG : back;
                    e.Graphics.FillRectangle(new SolidBrush(hover), rectBack);
                    Color accent = GetAccentColor("ToolStripItem.ActiveAccentColor");
                    e.Graphics.FillRectangle(new SolidBrush(accent), 0, 0, 2, e.Item.Height);
                }
                if (e.Item.Pressed)
                {
                    Color back2 = GetThemeColor("ToolStripMenu.DropDownBackColor");
                    Color border2 = GetThemeColor("ToolStripMenu.DropDownBorderColor");
                    if (back2 != Color.Empty && border2 != Color.Empty)
                    {
                        e.Graphics.FillRectangle(new SolidBrush(back2), new Rectangle(0, 0, e.Item.Width, e.Item.Height));
                        e.Graphics.DrawRectangle(new Pen(border2), new Rectangle(0, 0, e.Item.Width - 1, e.Item.Height - 1));
                    }
                    else renderer.DrawDropDownButtonBackground(e);
                }
            }
            else renderer.DrawDropDownButtonBackground(e);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                Color back2 = GetThemeColor("ToolStripMenu.MarginBackColor");
                Color border = GetThemeColor("ToolStripMenu.MarginBorderColor");
                if (back2 != Color.Empty || border != Color.Empty)
                {
                    Rectangle rect2 = new Rectangle(0, 0, e.AffectedBounds.Width, e.AffectedBounds.Height);
                    Color marginBg = back2 != Color.Empty ? back2 : this.colorTable.ImageMarginGradientBegin;
                    e.Graphics.FillRectangle(new SolidBrush(marginBg), rect2);
                    Rectangle rect = new Rectangle(e.AffectedBounds.Width, 0, 1, e.AffectedBounds.Height);
                    Color marginBorder = border != Color.Empty ? border : DockDrawHelper.ColorFlatSeparator;
                    e.Graphics.FillRectangle(new SolidBrush(marginBorder), rect);
                }
                else
                {
                    // VSCode-style: no image margin gradient, just pass through
                    renderer.DrawImageMargin(e);
                }
            }
            else renderer.DrawImageMargin(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                Color back = GetThemeColor("ToolStripItem.BackColor");
                Color border = GetThemeColor("ToolStripItem.BorderColor");
                Rectangle borderRect = new Rectangle(4, 2, ScaleHelper.Scale(18), ScaleHelper.Scale(18));
                Rectangle backRect = new Rectangle(5, 3, borderRect.Width - 2, borderRect.Height - 2);
                SolidBrush borderBrush = new SolidBrush(border == Color.Empty ? DockDrawHelper.ColorSelectedBG_Border : border);
                LinearGradientBrush backBrush = new LinearGradientBrush(backRect, back == Color.Empty ? DockDrawHelper.ColorSelectedBG_White : back, back == Color.Empty ? DockDrawHelper.ColorSelectedBG_Blue : back, LinearGradientMode.Vertical);
                e.Graphics.FillRectangle(borderBrush, borderRect);
                e.Graphics.FillRectangle(backBrush, backRect);
                Image image = PluginBase.MainForm.FindImageAndSetAdjust("485");
                e.Graphics.DrawImage(image, e.ImageRectangle, new Rectangle(Point.Empty, image.Size), GraphicsUnit.Pixel);
            }
            else renderer.DrawItemCheck(e);
        }

        protected override void OnRenderStatusStripSizingGrip(ToolStripRenderEventArgs e)
        {
            Color dark = GetThemeColor("ToolStrip.3dDarkColor");
            Color light = GetThemeColor("ToolStrip.3dLightColor");
            if (dark != Color.Empty && light != Color.Empty)
            {
                using SolidBrush darkBrush = new SolidBrush(dark), lightBrush = new SolidBrush(light);
                // Do we need to invert the drawing edge?
                bool rtl = (e.ToolStrip.RightToLeft == RightToLeft.Yes);
                // Find vertical position of the lowest grip line
                int y = e.AffectedBounds.Bottom - 3 * 2 + 1;
                // Draw three lines of grips
                for (int i = 3; i >= 1; i--)
                {
                    // Find the rightmost grip position on the line
                    int x = (rtl ? e.AffectedBounds.Left + 1 : e.AffectedBounds.Right - 3 * 2 + 1);
                    // Draw grips from right to left on line
                    for (int j = 0; j < i; j++)
                    {
                        // Just the single grip glyph
                        DrawGripGlyph(e.Graphics, x, y, darkBrush, lightBrush);
                        // Move left to next grip position
                        x -= (rtl ? -4 : 4);
                    }
                    // Move upwards to next grip line
                    y -= 4;
                }
            }
            else renderer.DrawStatusStripSizingGrip(e);
        }
        private void DrawGripGlyph(Graphics g, int x, int y, Brush darkBrush, Brush lightBrush)
        {
            g.FillRectangle(lightBrush, x + 1, y + 1, 2, 2);
            g.FillRectangle(darkBrush, x, y, 2, 2);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle dropDownRect = e.ArrowRectangle;
            Color color = GetThemeColor("ToolStripItem.ArrowColor");
            if (!e.Item.Enabled) e.ArrowColor = SystemColors.GrayText;
            else if (color != Color.Empty) e.ArrowColor = color;
            else e.ArrowColor = SystemColors.MenuText;
            using Brush brush = new SolidBrush(e.ArrowColor);
            Point[] arrow;
            int hor = ScaleHelper.Scale(2);
            int ver = ScaleHelper.Scale(2);
            Point middle = new Point(dropDownRect.Left + dropDownRect.Width / 2, dropDownRect.Top + dropDownRect.Height / 2);
            switch (e.Direction)
            {
                case ArrowDirection.Up:
                    arrow = new[] 
                    {
                        new Point(middle.X - hor, middle.Y + 1),
                        new Point(middle.X + hor + 1, middle.Y + 1),
                        new Point(middle.X, middle.Y - ver)
                    };
                    break;
                case ArrowDirection.Left:
                    arrow = new[] 
                    {
                        new Point(middle.X + hor, middle.Y - 2 * ver),
                        new Point(middle.X + hor, middle.Y + 2 * ver),
                        new Point(middle.X - hor, middle.Y)
                    };
                    break;
                case ArrowDirection.Right:
                    arrow = new[] 
                    {
                        new Point(middle.X - hor, middle.Y - 2 * ver),
                        new Point(middle.X - hor, middle.Y + 2 * ver),
                        new Point(middle.X + hor, middle.Y)
                    };
                    break;
                case ArrowDirection.Down:
                default:
                    arrow = new[] 
                    {
                        new Point(middle.X - hor, middle.Y - 1),
                        new Point(middle.X + hor + 1, middle.Y - 1),
                        new Point(middle.X, middle.Y + ver) 
                    };
                    break;
            }
            g.FillPolygon(brush, arrow);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer) 
            {
                Color text = Color.Empty;
                if (e.ToolStrip is StatusStrip) text = GetThemeColor("StatusStrip.ForeColor");
                else text = GetThemeColor("ToolStripItem.TextColor");
                if (text != Color.Empty) e.TextColor = text;
            }
            renderer.DrawItemText(e);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (renderer is ToolStripProfessionalRenderer)
            {
                // Do not render set blank image if its a checked. Workaround for incorrect menu width.
                if (e.Item is ToolStripMenuItem && ((ToolStripMenuItem)e.Item).Checked) return;
            }
            renderer.DrawItemImage(e);
        }

        #region Reuse Some Renderer Stuff

        protected override void OnRenderItemBackground(ToolStripItemRenderEventArgs e)
        {
            renderer.DrawItemBackground(e);
        }

        protected override void OnRenderLabelBackground(ToolStripItemRenderEventArgs e)
        {
            renderer.DrawLabelBackground(e);
        }

        protected override void OnRenderOverflowButtonBackground(ToolStripItemRenderEventArgs e)
        {
            renderer.DrawOverflowButtonBackground(e);
        }

        protected override void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e)
        {
            renderer.DrawSplitButton(e);
        }

        protected override void OnRenderToolStripContentPanelBackground(ToolStripContentPanelRenderEventArgs e)
        {
            renderer.DrawToolStripContentPanelBackground(e);
        }

        protected override void OnRenderToolStripPanelBackground(ToolStripPanelRenderEventArgs e)
        {
            renderer.DrawToolStripPanelBackground(e);
        }

        protected override void OnRenderToolStripStatusLabelBackground(ToolStripItemRenderEventArgs e)
        {
            renderer.DrawToolStripStatusLabelBackground(e);
        }

        #endregion

    }

}
