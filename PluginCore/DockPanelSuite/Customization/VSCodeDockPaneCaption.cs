using System;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
using PluginCore.Helpers;

namespace WeifenLuo.WinFormsUI.Docking
{
    internal class VSCodeDockPaneCaption : DockPaneCaptionBase
    {
        readonly ToolTip m_toolTip;

        public VSCodeDockPaneCaption(DockPane pane) : base(pane)
        {
            SuspendLayout();

            Font = PluginCore.PluginBase.Settings.DefaultFont;
            Components = new Container();
            m_toolTip = new ToolTip(Components);

            ResumeLayout();
        }

        FluentIconButton m_buttonClose;

        FluentIconButton ButtonClose
        {
            get
            {
                if (m_buttonClose is null)
                {
                    m_buttonClose = new FluentIconButton(FluentGlyph.Close, true);
                    m_buttonClose.AccessibleName = ToolTipClose;
                    m_toolTip.SetToolTip(m_buttonClose, ToolTipClose);
                    m_buttonClose.Click += Close_Click;
                    Controls.Add(m_buttonClose);
                }

                return m_buttonClose;
            }
        }

        FluentIconButton m_buttonAutoHide;

        FluentIconButton ButtonAutoHide
        {
            get
            {
                if (m_buttonAutoHide is null)
                {
                    m_buttonAutoHide = new FluentIconButton(FluentGlyph.Pin);
                    m_buttonAutoHide.AccessibleName = ToolTipAutoHide;
                    m_toolTip.SetToolTip(m_buttonAutoHide, ToolTipAutoHide);
                    m_buttonAutoHide.Click += AutoHide_Click;
                    Controls.Add(m_buttonAutoHide);
                }

                return m_buttonAutoHide;
            }
        }

        FluentIconButton m_buttonOptions;

        FluentIconButton ButtonOptions
        {
            get
            {
                if (m_buttonOptions is null)
                {
                    m_buttonOptions = new FluentIconButton(FluentGlyph.Options);
                    m_buttonOptions.AccessibleName = ToolTipOptions;
                    m_toolTip.SetToolTip(m_buttonOptions, ToolTipOptions);
                    m_buttonOptions.Click += Options_Click;
                    Controls.Add(m_buttonOptions);
                }
                return m_buttonOptions;
            }
        }

        IContainer Components { get; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Components.Dispose();
            base.Dispose(disposing);
        }

        static int TextGapTop => ScaleHelper.Scale(1);

        static int TextGapBottom => ScaleHelper.Scale(1);

        static int TextGapLeft => ScaleHelper.Scale(8);

        static int TextGapRight => ScaleHelper.Scale(8);

        static int ButtonGapTop => ScaleHelper.Scale(3);

        static int ButtonGapBottom => ScaleHelper.Scale(3);

        static int ButtonGapRight => ScaleHelper.Scale(4);

        static int ButtonGapBetween => ScaleHelper.Scale(2);

        static string _toolTipClose;

        static string ToolTipClose
        {
            get
            {   
                if (_toolTipClose is null)
                    // HACK: _toolTipClose = Strings.DockPaneCaption_ToolTipClose;
                    _toolTipClose = PluginCore.Localization.TextHelper.GetString("PluginCore.Docking.ToolTipClose");
                return _toolTipClose;
            }
        }

        static string _toolTipOptions;

        static string ToolTipOptions
        {
            get
            {
                if (_toolTipOptions is null)
                    // HACK: _toolTipOptions = Strings.DockPaneCaption_ToolTipOptions;
                    _toolTipOptions = PluginCore.Localization.TextHelper.GetString("PluginCore.Docking.ToolTipOptions");
                return _toolTipOptions;
            }
        }

        static string _toolTipAutoHide;

        static string ToolTipAutoHide
        {
            get
            {   
                if (_toolTipAutoHide is null)
                    // HACK: _toolTipAutoHide = Strings.DockPaneCaption_ToolTipAutoHide;
                    _toolTipAutoHide = PluginCore.Localization.TextHelper.GetString("PluginCore.Docking.ToolTipAutoHide");
                return _toolTipAutoHide;
            }
        }

        static Color InactiveBackColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.BackColor");
                if (color != Color.Empty) return color;
                color = PluginCore.PluginBase.MainForm.GetThemeColor("Chrome.BackColor");
                if (color != Color.Empty) return color;
                return Color.FromArgb(255, 0x1E, 0x1E, 0x1E);
            }
        }

        static Color ActiveBackColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.ActiveBackColor");
                if (color != Color.Empty) return color;
                return InactiveBackColor;
            }
        }

        static Color BorderColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.BorderColor");
                if (color != Color.Empty) return color;
                color = PluginCore.PluginBase.MainForm.GetThemeColor("Border.SubtleColor");
                if (color != Color.Empty) return color;
                return SystemColors.ControlDark;
            }
        }

        static Color ActiveTextColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("Text.PrimaryColor");
                return color != Color.Empty ? color : SystemColors.ActiveCaptionText;
            }
        }

        static Color InactiveTextColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("Text.SecondaryColor");
                return color != Color.Empty ? color : SystemColors.ControlText;
            }
        }

        Color TextColor
        {
            get
            {
                Color color = Color.Empty;
                if (DockPane.IsActivated) color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.ActiveForeColor");
                if (!DockPane.IsActivated || color == Color.Empty)
                {
                    color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.ForeColor");
                }
                if (color != Color.Empty) return color;
                return DockPane.IsActivated ? ActiveTextColor : InactiveTextColor;
            }
        }

        Color ImageColor
        {
            get
            {
                Color color;
                if (DockPane.IsActivated) color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.ActiveImageColor");
                else color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneCaption.ImageColor");
                if (color != Color.Empty) return color;
                return TextColor;
            }
        }

        static readonly TextFormatFlags _textFormat =
            TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis |
            TextFormatFlags.VerticalCenter;

        TextFormatFlags TextFormat
        {
            get
            {
                if (RightToLeft == RightToLeft.No)
                    return _textFormat;
                return _textFormat | TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            }
        }

        protected internal override int MeasureHeight()
        {
            int height = Font.Height + TextGapTop + TextGapBottom;
            int minHeight = ScaleHelper.Scale(26);
            return Math.Max(height, minHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawCaption(e.Graphics);
        }

        void SyncButton(FluentIconButton button, Color surface, Color iconColor)
        {
            if (button is null) return;
            if (button.BackColor != surface) button.BackColor = surface;
            if (button.ForeColor != iconColor) button.ForeColor = iconColor;
        }

        void DrawCaption(Graphics g)
        {
            if (ClientRectangle.Width == 0 || ClientRectangle.Height == 0)
                return;

            bool active = DockPane.IsActivated;
            Color back = active ? ActiveBackColor : InactiveBackColor;
            if (BackColor != back) BackColor = back;

            using (var fillBrush = new SolidBrush(back))
            {
                g.FillRectangle(fillBrush, ClientRectangle);
            }

            Color iconColor = ImageColor;
            SyncButton(m_buttonClose, back, iconColor);
            SyncButton(m_buttonAutoHide, back, iconColor);
            SyncButton(m_buttonOptions, back, iconColor);

            Rectangle fixedRect = ClientRectangle;
            fixedRect.Height -= 1;
            fixedRect.Width -= 1;
            using (var borderPen = new Pen(BorderColor))
            {
                g.DrawRectangle(borderPen, fixedRect);
            }

            if (active)
            {
                Color accent = DockPanelStripRenderer.GetAccentColor("VSCodeDockPaneCaption.ActiveAccentColor");
                int stripe = Math.Max(1, ScaleHelper.Scale(2));
                using var accentBrush = new SolidBrush(accent);
                g.FillRectangle(accentBrush, ClientRectangle.X, ClientRectangle.Y, stripe, Math.Max(0, ClientRectangle.Height - 1));
            }

            Rectangle rectCaption = ClientRectangle;

            Rectangle rectCaptionText = rectCaption;
            rectCaptionText.X += TextGapLeft;
            rectCaptionText.Width -= TextGapLeft + TextGapRight;
            rectCaptionText.Width -= ButtonGapRight + ButtonClose.Width;
            if (ShouldShowAutoHideButton)
                rectCaptionText.Width -= ButtonAutoHide.Width + ButtonGapBetween;
            if (HasTabPageContextMenu)
                rectCaptionText.Width -= ButtonOptions.Width + ButtonGapBetween;
            rectCaptionText.Y += TextGapTop;
            rectCaptionText.Height -= TextGapTop + TextGapBottom;
            TextRenderer.DrawText(g, DockPane.CaptionText, Font, DrawHelper.RtlTransform(this, rectCaptionText), TextColor, TextFormat);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            SetButtonsPosition();
            base.OnLayout (levent);
        }

        protected override void OnRefreshChanges()
        {
            SetButtons();
            Invalidate();
        }

        bool CloseButtonEnabled => DockPane.ActiveContent?.DockHandler.CloseButton ?? false;

        bool ShouldShowAutoHideButton => !DockPane.IsFloat;

        void SetButtons()
        {
            ButtonClose.Enabled = CloseButtonEnabled;
            ButtonAutoHide.Visible = ShouldShowAutoHideButton;
            ButtonAutoHide.Glyph = DockPane.IsAutoHide ? FluentGlyph.Unpin : FluentGlyph.Pin;
            ButtonOptions.Visible = HasTabPageContextMenu;
            ButtonClose.RefreshChanges();
            ButtonAutoHide.RefreshChanges();
            ButtonOptions.RefreshChanges();
            
            SetButtonsPosition();
        }

        void SetButtonsPosition()
        {
            // set the size and location for close and auto-hide buttons
            Rectangle rectCaption = ClientRectangle;
            int buttonHeight = Math.Max(ScaleHelper.Scale(16), rectCaption.Height - ButtonGapTop - ButtonGapBottom);
            int buttonWidth = buttonHeight;
            Size buttonSize = new Size(buttonWidth, buttonHeight);
            int x = rectCaption.X + rectCaption.Width - 1 - ButtonGapRight - buttonWidth;
            int y = rectCaption.Y + ButtonGapTop;
            Point point = new Point(x, y);
            ButtonClose.Bounds = DrawHelper.RtlTransform(this, new Rectangle(point, buttonSize));
            point.Offset(-(buttonWidth + ButtonGapBetween), 0);
            ButtonAutoHide.Bounds = DrawHelper.RtlTransform(this, new Rectangle(point, buttonSize));
            if (ShouldShowAutoHideButton)
                point.Offset(-(buttonWidth + ButtonGapBetween), 0);
            ButtonOptions.Bounds = DrawHelper.RtlTransform(this, new Rectangle(point, buttonSize));
        }

        void Close_Click(object sender, EventArgs e)
        {
            DockPane.CloseActiveContent();
        }

        void AutoHide_Click(object sender, EventArgs e)
        {
            if (!DockPane.IsAutoHide)
                DockPane.ActiveContent.DockHandler.GiveUpFocus();
            DockPane.DockState = DockHelper.ToggleAutoHideState(DockPane.DockState);
        }

        void Options_Click(object sender, EventArgs e)
        {
            ShowTabPageContextMenu(PointToClient(MousePosition));
        }

        protected override void OnRightToLeftChanged(EventArgs e)
        {
            base.OnRightToLeftChanged(e);
            PerformLayout();
        }
    }
}
