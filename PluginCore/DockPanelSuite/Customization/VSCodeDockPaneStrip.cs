using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.ComponentModel;
using System.Collections.Generic;
using PluginCore.DockPanelSuite;
using PluginCore.Helpers;

namespace WeifenLuo.WinFormsUI.Docking
{
    internal class VSCodeDockPaneStrip : DockPaneStripBase
    {
        class TabVSCode : Tab
        {
            public TabVSCode(IDockContent content)
                : base(content)
            {
            }

            public int TabX { get; set; }
            public int TabWidth { get; set; }
            public int MaxWidth { get; set; }
            protected internal bool Flag { get; set; }
        }

        protected internal override Tab CreateTab(IDockContent content) => new TabVSCode(content);

        static bool IsFluentTabStyle
        {
            get
            {
                string style = PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabStyle");
                return string.Equals(style, "Fluent", StringComparison.OrdinalIgnoreCase);
            }
        }

        static int FluentCornerRadius
        {
            get
            {
                int corner = Math.Min(FluentDrawHelper.GetThemeInt("Layout.CornerRadius", 6), 6);
                return corner <= 0 ? 0 : ScaleHelper.Scale(corner);
            }
        }

        #region consts
        // CHANGED - NICK
        const int _ToolWindowStripGapTop = 0;
        const int _ToolWindowStripGapBottom = 1;
        const int _ToolWindowStripGapLeft = 0;
        const int _ToolWindowStripGapRight = 0;
        const int _ToolWindowImageHeight = 16;
        const int _ToolWindowImageWidth = 16;
        const int _ToolWindowImageGapTop = 3;
        const int _ToolWindowImageGapBottom = 1;
        const int _ToolWindowImageGapLeft = 4;
        const int _ToolWindowImageGapRight = 0;
        const int _ToolWindowTextGapRight = 2;
        const int _ToolWindowTabSeperatorGapTop = 3;
        const int _ToolWindowTabSeperatorGapBottom = 3;

        const int _DocumentStripGapTop = 0;
        const int _DocumentStripGapBottom = 0;
        const int _DocumentTabMaxWidth = 200;
        const int _DocumentButtonGapTop = 1; // VSCode 1.151: compact buttons
        const int _DocumentButtonGapBottom = 1;
        const int _DocumentButtonGapBetween = 0;
        const int _DocumentButtonGapRight = 2;
        const int _DocumentTabGapTop = 0; // VSCode-style: tighter top gap
        const int _DocumentTabGapLeft = 0;
        const int _DocumentTabGapRight = 0; // VSCode-style: no gap between tabs
        const int _DocumentIconGapBottom = 2;
        const int _DocumentIconGapLeft = 6; // VSCode 1.151: tighter icon gap
        const int _DocumentIconGapRight = 0;
        const int _DocumentIconHeight = 16;
        const int _DocumentIconWidth = 16;
        const int _DocumentTextGapRight = 3;
        const int _DocumentCloseButtonGapText = 2; // gap between tab text and the in-tab close button
        #endregion

        static int DocumentCloseButtonSize => ScaleHelper.Scale(_DocumentIconHeight);

        static int DocumentCloseButtonGapText => ScaleHelper.Scale(_DocumentCloseButtonGapText);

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

        FluentIconButton m_buttonWindowList;

        FluentIconButton ButtonWindowList
        {
            get
            {
                if (m_buttonWindowList is null)
                {
                    m_buttonWindowList = new FluentIconButton(FluentGlyph.Options);
                    m_buttonWindowList.AccessibleName = ToolTipSelect;
                    m_toolTip.SetToolTip(m_buttonWindowList, ToolTipSelect);
                    m_buttonWindowList.Click += WindowList_Click;
                    Controls.Add(m_buttonWindowList);
                }

                return m_buttonWindowList;
            }
        }

        readonly ToolTip m_toolTip;
        IContainer Components { get; }

        // Tab under the mouse (hover) and tab that currently shows the close button
        // inside itself (the hovered tab, or the active tab when no hover).
        TabVSCode m_hoverTab;
        TabVSCode m_closeButtonTab;

        #region Customizable Properties

        static int ToolWindowStripGapTop => ScaleHelper.Scale(_ToolWindowStripGapTop);

        static int ToolWindowStripGapBottom => ScaleHelper.Scale(_ToolWindowStripGapBottom);

        static int ToolWindowStripGapLeft => ScaleHelper.Scale(_ToolWindowStripGapLeft);

        static int ToolWindowStripGapRight => ScaleHelper.Scale(_ToolWindowStripGapRight);

        static int ToolWindowImageHeight => ScaleHelper.Scale(_ToolWindowImageHeight);

        static int ToolWindowImageWidth => ScaleHelper.Scale(_ToolWindowImageWidth);

        static int ToolWindowImageGapTop => ScaleHelper.Scale(_ToolWindowImageGapTop);

        static int ToolWindowImageGapBottom => ScaleHelper.Scale(_ToolWindowImageGapBottom);

        static int ToolWindowImageGapLeft => ScaleHelper.Scale(_ToolWindowImageGapLeft);

        static int ToolWindowImageGapRight => ScaleHelper.Scale(_ToolWindowImageGapRight);

        static int ToolWindowTextGapRight => ScaleHelper.Scale(_ToolWindowTextGapRight);

        static int ToolWindowTabSeperatorGapTop => ScaleHelper.Scale(_ToolWindowTabSeperatorGapTop);

        static int ToolWindowTabSeperatorGapBottom => ScaleHelper.Scale(_ToolWindowTabSeperatorGapBottom);

        static string _toolTipClose;

        static string ToolTipClose
        {
            get
            {   
                if (_toolTipClose is null)
                    // HACK: _toolTipClose = Strings.DockPaneStrip_ToolTipClose;
                    _toolTipClose = PluginCore.Localization.TextHelper.GetString("PluginCore.Docking.ToolTipClose");
                return _toolTipClose;
            }
        }

        static string _toolTipSelect;

        static string ToolTipSelect
        {
            get
            {   
                if (_toolTipSelect is null)
                    // HACK: _toolTipSelect = Strings.DockPaneStrip_ToolTipWindowList;
                    _toolTipSelect = PluginCore.Localization.TextHelper.GetString("PluginCore.Docking.ToolTipWindowList");
                return _toolTipSelect;
            }
        }

        TextFormatFlags ToolWindowTextFormat
        {
            get
            {   
                const TextFormatFlags textFormat = TextFormatFlags.EndEllipsis
                                                   | TextFormatFlags.HorizontalCenter
                                                   | TextFormatFlags.SingleLine
                                                   | TextFormatFlags.VerticalCenter;
                if (RightToLeft == RightToLeft.Yes) return textFormat | TextFormatFlags.RightToLeft | TextFormatFlags.Right;
                return textFormat;
            }
        }

        static int DocumentStripGapTop => _DocumentStripGapTop;

        static int DocumentStripGapBottom => _DocumentStripGapBottom;

        TextFormatFlags DocumentTextFormat
        {
            get
            {   
                 const TextFormatFlags textFormat = TextFormatFlags.SingleLine
                                                    | TextFormatFlags.VerticalCenter
                                                    | TextFormatFlags.PreserveGraphicsClipping
                                                    | TextFormatFlags.HorizontalCenter;
                 if (RightToLeft == RightToLeft.Yes) return textFormat | TextFormatFlags.RightToLeft;
                 return textFormat;
            }
        }

        static int DocumentTabMaxWidth => ScaleHelper.Scale(_DocumentTabMaxWidth);

        static int DocumentButtonGapTop => ScaleHelper.Scale(_DocumentButtonGapTop);

        static int DocumentButtonGapBottom => ScaleHelper.Scale(_DocumentButtonGapBottom);

        static int DocumentButtonGapBetween => ScaleHelper.Scale(_DocumentButtonGapBetween);

        static int DocumentButtonGapRight => ScaleHelper.Scale(_DocumentButtonGapRight);

        // HACK
        static int DocumentTabGapTop
        {
            get
            {
                var tabPadding = PluginCore.PluginBase.MainForm.GetThemeValue("Layout.TabPadding");
                if (!string.IsNullOrEmpty(tabPadding))
                {
                    var parts = tabPadding.Split(',');
                    if (parts.Length >= 2 && int.TryParse(parts[1].Trim(), out var top))
                        return ScaleHelper.Scale(top);
                }
                return PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabSize") switch
                {
                    "Large" => ScaleHelper.Scale(_DocumentTabGapTop - 2),
                    _ => ScaleHelper.Scale(_DocumentTabGapTop)
                };
            }
        }

        static int DocumentTabGapLeft
        {
            get
            {
                var tabPadding = PluginCore.PluginBase.MainForm.GetThemeValue("Layout.TabPadding");
                if (!string.IsNullOrEmpty(tabPadding))
                {
                    var parts = tabPadding.Split(',');
                    if (parts.Length >= 1 && int.TryParse(parts[0].Trim(), out var left))
                        return ScaleHelper.Scale(left);
                }
                return ScaleHelper.Scale(_DocumentTabGapLeft);
            }
        }

        static int DocumentTabGapRight
        {
            get
            {
                var tabPadding = PluginCore.PluginBase.MainForm.GetThemeValue("Layout.TabPadding");
                if (!string.IsNullOrEmpty(tabPadding))
                {
                    var parts = tabPadding.Split(',');
                    if (parts.Length >= 3 && int.TryParse(parts[2].Trim(), out var right))
                        return ScaleHelper.Scale(right);
                }
                return ScaleHelper.Scale(_DocumentTabGapRight);
            }
        }

        static int DocumentIconGapBottom => ScaleHelper.Scale(_DocumentIconGapBottom);

        // HACK
        static int DocumentIconGapLeft
        {
            get
            {
                return PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabStyle") switch
                {
                    "Rect" => ScaleHelper.Scale(_DocumentIconGapLeft - 4),
                    _ => ScaleHelper.Scale(_DocumentIconGapLeft)
                };
            }
        }

        static int DocumentIconGapRight => ScaleHelper.Scale(_DocumentIconGapRight);

        static int DocumentIconWidth => ScaleHelper.Scale(_DocumentIconWidth);

        static int DocumentIconHeight => ScaleHelper.Scale(_DocumentIconHeight);

        static int DocumentTextGapRight => ScaleHelper.Scale(_DocumentTextGapRight);

        static Color ToolWindowTabActiveBorderColor
        {
            get
            {
                var color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ToolActiveBorderColor");
                return color != Color.Empty ? color : SystemColors.ControlDark;
            }
        }

        static Color ToolWindowTabInactiveBorderColor
        {
            get 
            {
                var color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ToolBorderColor");
                return color;
            }
        }

        // HACK
        static Color DocumentTabActiveBorderColor
        {
            get 
            {
                var color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocTabActiveBorder");
                return color != Color.Empty ? color : SystemColors.ControlDark;
            }
        }

        // HACK
        static Color DocumentTabInactiveBorderColor
        {
            get 
            {
                var color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocTabInactiveBorder");
                return color != Color.Empty ? color : SystemColors.ControlDark;
            }
        }

        // HACK
        static Color ToolWindowActiveBackgroundColor
        {
            get 
            {
                var color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ToolActiveBackColor");
                if (color != Color.Empty) return color;
                return PluginCore.PluginBase.Settings.UseSystemColors ? SystemColors.Control : Color.White;
            }
        }

        // HACK
        static Color DocumentActiveBackgroundColor
        {
            get 
            {
                var color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocActiveBackColor");
                if (color != Color.Empty) return color;
                return PluginCore.PluginBase.Settings.UseSystemColors ? SystemColors.ControlLightLight : Color.White;
            }
        }

        static Color DocumentInactiveBackgroundColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocInactiveBackColor");
                if (color != Color.Empty) return color;
                return PluginCore.PluginBase.Settings.UseSystemColors ? SystemColors.ControlLight : Color.FromArgb(255, 0x18, 0x18, 0x18);
            }
        }

        static Color ColorToolWindowActiveText
        {
            get 
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ToolActiveForeColor");
                if (color == Color.Empty) color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ForeColor");
                if (color != Color.Empty) return color;
                return SystemColors.ControlText;
            }
        }

        static Color ColorDocumentActiveText
        {
            get 
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocTabActiveForeColor");
                if (color == Color.Empty) color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.TabForeColor");
                if (color != Color.Empty) return color;
                return SystemColors.ControlText;
            }
        }

        static Color ColorToolWindowInactiveText
        {
            get 
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ForeColor");
                if (color != Color.Empty) return color;
                return SystemColors.ControlDarkDark;
            }
        }

        static Color ColorDocumentInactiveText
        {
            get 
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.TabForeColor");
                if (color != Color.Empty) return color;
                return SystemColors.ControlText;
            }
        }

        static Color ImageColor
        {
            get
            {
                Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ImageColor");
                if (color != Color.Empty) return color;
                return ColorDocumentActiveText;
            }
        }

        #endregion

        public VSCodeDockPaneStrip(DockPane pane) : base(pane)
        {
            SetStyle(ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.AllPaintingInWmPaint, true);

            SuspendLayout();

            Font = PluginCore.PluginBase.Settings.DefaultFont;
            
            Components = new Container();
            m_toolTip = new ToolTip(Components);
            m_selectMenu = new ContextMenuStrip(Components);
            m_selectMenu.Font = PluginCore.PluginBase.Settings.DefaultFont;
            m_selectMenu.ImageScalingSize = ScaleHelper.Scale(new Size(16, 16));
            m_selectMenu.Renderer = new DockPanelStripRenderer(false);
            m_selectMenu.MouseWheel += ContextMenu_MouseWheel;

            ResumeLayout();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Components.Dispose();
            base.Dispose (disposing);
        }

        Font m_boldFont;

        Font BoldFont => m_boldFont ??= new Font(Font, FontStyle.Bold);

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (m_boldFont != null)
            {
                m_boldFont.Dispose();
                m_boldFont = null;
            }
        }

        int FirstDisplayingTab { get; set; }

        int m_startDisplayingTab;

        int StartDisplayingTab
        {
            get => m_startDisplayingTab;
            set
            {
                m_startDisplayingTab = value;
                Invalidate();
            }
        }

        int EndDisplayingTab { get; set; }

        bool m_documentTabsOverflow;

        bool DocumentTabsOverflow
        {
            set
            {
                if (m_documentTabsOverflow == value) return;
                m_documentTabsOverflow = value;
                ButtonWindowList.Glyph = value ? FluentGlyph.Overflow : FluentGlyph.Options;
            }
        }

        protected internal override int MeasureHeight()
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                return MeasureHeight_ToolWindow();
            return MeasureHeight_Document();
        }

        int MeasureHeight_ToolWindow()
        {
            if (DockPane.IsAutoHide || Tabs.Count <= 1)
                return 0;

            int height = Math.Max(Font.Height, ToolWindowImageHeight + ToolWindowImageGapTop + ToolWindowImageGapBottom)
                + ToolWindowStripGapTop + ToolWindowStripGapBottom;

            return height;
        }

        int MeasureHeight_Document()
        {
            int height = Math.Max(Font.Height + DocumentTabGapTop,
                ButtonClose.Height + DocumentButtonGapTop + DocumentButtonGapBottom)
                + DocumentStripGapBottom + DocumentStripGapTop;
            if (IsFluentTabStyle)
            {
                height = Math.Max(height, ScaleHelper.Scale(30));
            }

            return height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Appearance == DockPane.AppearanceStyle.Document)
            {
               Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocBackColor");
               if (color != Color.Empty)
               {
                   if (BackColor != color) BackColor = color;
               }
               else if (PluginCore.PluginBase.Settings.UseSystemColors)
               {
                   if (BackColor != SystemColors.ControlLight)
                   {
                       BackColor = SystemColors.ControlLight;
                   }
               }
               else if (BackColor != Color.FromArgb(228, 226, 213))
               {
                   BackColor = Color.FromArgb(228, 226, 213);
               }
            }
            else
            {
               Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ToolBackColor");
               if (color != Color.Empty)
               {
                   if (BackColor != color) BackColor = color;
               }
               else if (BackColor != SystemColors.Control)
               {
                   BackColor = SystemColors.Control;
               }
            }
            SyncButtonColors();
            base.OnPaint(e);
            CalculateTabs();
            if (Appearance == DockPane.AppearanceStyle.Document && DockPane.ActiveContent != null)
            {
                if (EnsureDocumentTabVisible(DockPane.ActiveContent, false)) CalculateTabs();
            }
            UpdateCloseButton();
            DrawTabStrip(e.Graphics);
        }

        protected override void OnRefreshChanges()
        {
            SetInertButtons();
            SyncButtonColors();
            UpdateCloseButton();
            Invalidate();
        }

        /// <summary>
        /// Moves the close button into the hovered tab, or back to the active tab.
        /// </summary>
        void UpdateCloseButton()
        {
            if (m_hoverTab != null && Tabs.IndexOf(m_hoverTab) < 0)
                m_hoverTab = null;

            ShowCloseButtonOnTab(m_hoverTab ?? GetActiveDocumentTab());
        }

        TabVSCode GetActiveDocumentTab()
        {
            if (Appearance != DockPane.AppearanceStyle.Document)
                return null;

            foreach (TabVSCode tab in Tabs)
            {
                if (tab.Content == DockPane.ActiveContent)
                    return tab;
            }
            return null;
        }

        void ShowCloseButtonOnTab(TabVSCode tab)
        {
            if (m_buttonClose is null)
                return;

            if (Appearance != DockPane.AppearanceStyle.Document || tab == null)
                tab = null;
            else if (Tabs.IndexOf(tab) < 0 || !tab.Content.DockHandler.CloseButton)
                tab = null;

            bool changed = !ReferenceEquals(tab, m_closeButtonTab);
            m_closeButtonTab = tab;

            int size = DocumentCloseButtonSize;
            if (tab == null || tab.TabWidth <= size + DocumentTextGapRight)
            {
                // Not enough room in the tab (or nothing to close)
                m_buttonClose.Bounds = new Rectangle(-size - 10, -size, size, size);
            }
            else
            {
                Rectangle rect = GetTabRectangle(Tabs.IndexOf(tab));
                int x = rect.Right - DocumentTextGapRight - size;
                int y = rect.Y + (rect.Height - size) / 2;
                m_buttonClose.Bounds = DrawHelper.RtlTransform(this, new Rectangle(x, y, size, size));
                m_buttonClose.Enabled = true;
            }

            if (changed)
                Invalidate();
        }

        void SyncButtonColors()
        {
            Color back = BackColor;
            Color icon = ImageColor;
            if (m_buttonClose != null)
            {
                if (m_buttonClose.BackColor != back) m_buttonClose.BackColor = back;
                if (m_buttonClose.ForeColor != icon) m_buttonClose.ForeColor = icon;
            }
            if (m_buttonWindowList != null)
            {
                if (m_buttonWindowList.BackColor != back) m_buttonWindowList.BackColor = back;
                if (m_buttonWindowList.ForeColor != icon) m_buttonWindowList.ForeColor = icon;
            }
        }

        protected internal override GraphicsPath GetOutline(int index)
        {

            if (Appearance == DockPane.AppearanceStyle.Document)
                return GetOutline_Document(index);
            return GetOutline_ToolWindow(index);

        }

        GraphicsPath GetOutline_Document(int index)
        {
            Rectangle rectTab = GetTabRectangle(index);
            rectTab.X -= rectTab.Height / 2;
            rectTab.Intersect(TabsRectangle);
            rectTab = RectangleToScreen(DrawHelper.RtlTransform(this, rectTab));
            Rectangle rectPaneClient = DockPane.RectangleToScreen(DockPane.ClientRectangle);

            GraphicsPath path = new GraphicsPath();
            using (GraphicsPath pathTab = GetTabOutline_Document(Tabs[index], true, true, true))
            {
                path.AddPath(pathTab, true);
            }
            path.AddLine(rectTab.Right, rectTab.Bottom, rectPaneClient.Right, rectTab.Bottom);
            path.AddLine(rectPaneClient.Right, rectTab.Bottom, rectPaneClient.Right, rectPaneClient.Bottom);
            path.AddLine(rectPaneClient.Right, rectPaneClient.Bottom, rectPaneClient.Left, rectPaneClient.Bottom);
            path.AddLine(rectPaneClient.Left, rectPaneClient.Bottom, rectPaneClient.Left, rectTab.Bottom);
            path.AddLine(rectPaneClient.Left, rectTab.Bottom, rectTab.Right, rectTab.Bottom);
            return path;
        }

        GraphicsPath GetOutline_ToolWindow(int index)
        {
            Rectangle rectTab = GetTabRectangle(index);
            rectTab.Intersect(TabsRectangle);
            rectTab = RectangleToScreen(DrawHelper.RtlTransform(this, rectTab));
            Rectangle rectPaneClient = DockPane.RectangleToScreen(DockPane.ClientRectangle);

            GraphicsPath path = new GraphicsPath();
            using (GraphicsPath pathTab = GetTabOutline(Tabs[index], true, true))
            {
                path.AddPath(pathTab, true);
            }
            path.AddLine(rectTab.Left, rectTab.Top, rectPaneClient.Left, rectTab.Top);
            path.AddLine(rectPaneClient.Left, rectTab.Top, rectPaneClient.Left, rectPaneClient.Top);
            path.AddLine(rectPaneClient.Left, rectPaneClient.Top, rectPaneClient.Right, rectPaneClient.Top);
            path.AddLine(rectPaneClient.Right, rectPaneClient.Top, rectPaneClient.Right, rectTab.Top);
            path.AddLine(rectPaneClient.Right, rectTab.Top, rectTab.Right, rectTab.Top);
            return path;
        }

        void CalculateTabs()
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                CalculateTabs_ToolWindow();
            else
                CalculateTabs_Document();
        }

        void CalculateTabs_ToolWindow()
        {
            if (Tabs.Count <= 1 || DockPane.IsAutoHide)
                return;

            Rectangle rectTabStrip = TabStripRectangle;

            // Calculate tab widths
            int countTabs = Tabs.Count;
            foreach (TabVSCode tab in Tabs)
            {
                tab.MaxWidth = GetMaxTabWidth(Tabs.IndexOf(tab));
                tab.Flag = false;
            }

            // Set tab whose max width less than average width
            int totalWidth = rectTabStrip.Width - ToolWindowStripGapLeft - ToolWindowStripGapRight;
            int totalAllocatedWidth = 0;
            int averageWidth = totalWidth / countTabs;
            int remainedTabs = countTabs;
            bool anyWidthWithinAverage;
            for (anyWidthWithinAverage=true; anyWidthWithinAverage && remainedTabs>0;)
            {
                anyWidthWithinAverage = false;
                foreach (TabVSCode tab in Tabs)
                {
                    if (tab.Flag)
                        continue;

                    if (tab.MaxWidth <= averageWidth)
                    {
                        tab.Flag = true;
                        tab.TabWidth = tab.MaxWidth;
                        totalAllocatedWidth += tab.TabWidth;
                        anyWidthWithinAverage = true;
                        remainedTabs--;
                    }
                }
                if (remainedTabs != 0)
                    averageWidth = (totalWidth - totalAllocatedWidth) / remainedTabs;
            }

            // If any tab width not set yet, set it to the average width
            if (remainedTabs > 0)
            {
                int roundUpWidth = (totalWidth - totalAllocatedWidth) - (averageWidth * remainedTabs);
                foreach (TabVSCode tab in Tabs)
                {
                    if (tab.Flag)
                        continue;

                    tab.Flag = true;
                    if (roundUpWidth > 0)
                    {
                        tab.TabWidth = averageWidth + 1;
                        roundUpWidth --;
                    }
                    else
                        tab.TabWidth = averageWidth;
                }
            }

            // Set the X position of the tabs
            int x = rectTabStrip.X + ToolWindowStripGapLeft;
            foreach (TabVSCode tab in Tabs)
            {
                tab.TabX = x;
                x += tab.TabWidth;
            }
        }

        bool CalculateDocumentTab(Rectangle rectTabStrip, ref int x, int index)
        {
            bool overflow = false;

            TabVSCode tab = Tabs[index] as TabVSCode;
            tab.MaxWidth = GetMaxTabWidth(index);
            int width = Math.Min(tab.MaxWidth, DocumentTabMaxWidth);
            if (x + width < rectTabStrip.Right || index == StartDisplayingTab)
            {
                tab.TabX = x;
                tab.TabWidth = width;
                EndDisplayingTab = index;
            }
            else
            {
                tab.TabX = 0;
                tab.TabWidth = 0;
                overflow = true;
            }
            x += width;
            if (IsFluentTabStyle) x += ScaleHelper.Scale(2);

            return overflow;
        }

        /// <summary>
        /// Calculate which tabs are displayed and in what order.
        /// </summary>
        void CalculateTabs_Document()
        {
            if (m_startDisplayingTab >= Tabs.Count)
                m_startDisplayingTab = 0;

            int x = 0;
            Rectangle rectTabStrip = TabsRectangle;

            string tabStyle = PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabStyle");

            // HACK
            if (tabStyle == "Rect") x = rectTabStrip.X;
            else if (IsFluentTabStyle) x = rectTabStrip.X + ScaleHelper.Scale(2);
            else x = rectTabStrip.X + rectTabStrip.Height / 2;

            bool overflow = false;

            // Originally all new documents that were considered overflow
            // (not enough pane strip space to show all tabs) were added to
            // the far left (assuming not right to left) and the tabs on the
            // right were dropped from view. If StartDisplayingTab is not 0
            // then we are dealing with making sure a specific tab is kept in focus.
            if (m_startDisplayingTab > 0)
            {
                int tempX = x;
                TabVSCode tab = Tabs[m_startDisplayingTab] as TabVSCode;
                tab.MaxWidth = GetMaxTabWidth(m_startDisplayingTab);

                // Add the active tab and tabs to the left
                for (int i = StartDisplayingTab; i >= 0; i--)
                    CalculateDocumentTab(rectTabStrip, ref tempX, i);

                // Store which tab is the first one displayed so that it
                // will be drawn correctly (without part of the tab cut off)
                FirstDisplayingTab = EndDisplayingTab;

                tempX = x; // Reset X location because we are starting over

                // Start with the first tab displayed - name is a little misleading.
                // Loop through each tab and set its location. If there is not enough
                // room for all of them overflow will be returned.
                for (int i = EndDisplayingTab; i < Tabs.Count; i++)
                    overflow = CalculateDocumentTab(rectTabStrip, ref tempX, i);

                // If not all tabs are shown then we have an overflow.
                if (FirstDisplayingTab != 0)
                    overflow = true;
            }
            else
            {
                for (int i = StartDisplayingTab; i < Tabs.Count; i++)
                    overflow = CalculateDocumentTab(rectTabStrip, ref x, i);
                for (int i = 0; i < StartDisplayingTab; i++)
                    overflow = CalculateDocumentTab(rectTabStrip, ref x, i);

                FirstDisplayingTab = StartDisplayingTab;
            }

            if (!overflow)
            {
                m_startDisplayingTab = 0;
                FirstDisplayingTab = 0;

                // HACK
                if (tabStyle == "Rect") x = rectTabStrip.X;
                else if (IsFluentTabStyle) x = rectTabStrip.X + ScaleHelper.Scale(2);
                else x = rectTabStrip.X + rectTabStrip.Height / 2;

                foreach (TabVSCode tab in Tabs)
                {
                    tab.TabX = x;
                    x += tab.TabWidth;
                }
            }
            DocumentTabsOverflow = overflow;
        }

        protected internal override void EnsureTabVisible(IDockContent content)
        {
            if (Appearance != DockPane.AppearanceStyle.Document || !Tabs.Contains(content))
                return;

            CalculateTabs();
            EnsureDocumentTabVisible(content, true);
        }

        bool EnsureDocumentTabVisible(IDockContent content, bool repaint)
        {
            int index = Tabs.IndexOf(content);
            TabVSCode tab = Tabs[index] as TabVSCode;
            if (tab.TabWidth != 0)
                return false;

            StartDisplayingTab = index;
            if (repaint)
                Invalidate();

            return true;
        }

        int GetMaxTabWidth(int index)
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                return GetMaxTabWidth_ToolWindow(index);
            return GetMaxTabWidth_Document(index);
        }

        int GetMaxTabWidth_ToolWindow(int index)
        {
            IDockContent content = Tabs[index].Content;
            Size sizeString = TextRenderer.MeasureText(content.DockHandler.TabText, Font);
            return ToolWindowImageWidth + sizeString.Width + ToolWindowImageGapLeft
                + ToolWindowImageGapRight + ToolWindowTextGapRight;
        }

        int GetMaxTabWidth_Document(int index)
        {
            IDockContent content = Tabs[index].Content;

            int height = GetTabRectangle_Document(index).Height;

            Font measureFont = IsFluentTabStyle ? Font : BoldFont;
            Size sizeText = TextRenderer.MeasureText(content.DockHandler.TabText, measureFont, new Size(DocumentTabMaxWidth, height), DocumentTextFormat);

            // The close button lives inside its tab, so that tab is wider to make room.
            int closeWidth = (Tabs[index] == m_closeButtonTab)
                ? DocumentCloseButtonSize + DocumentCloseButtonGapText
                : 0;

            if (DockPane.DockPanel.ShowDocumentIcon)
                return sizeText.Width + DocumentIconWidth + DocumentIconGapLeft + DocumentIconGapRight + DocumentTextGapRight + closeWidth;
            return sizeText.Width + DocumentIconGapLeft + DocumentTextGapRight + closeWidth;
        }

        void DrawTabStrip(Graphics g)
        {
            if (Appearance == DockPane.AppearanceStyle.Document)
                DrawTabStrip_Document(g);
            else
                DrawTabStrip_ToolWindow(g);
        }

        void DrawTabStrip_Document(Graphics g)
        {
            int count = Tabs.Count;
            if (count == 0)
                return;

            Rectangle rectTabStrip = TabStripRectangle;

            // Draw the tabs
            Rectangle rectTabOnly = TabsRectangle;
            Rectangle rectTab = Rectangle.Empty;
            TabVSCode tabActive = null;
            g.SetClip(DrawHelper.RtlTransform(this, rectTabOnly));
            for (int i=0; i<count; i++)
            {
                rectTab = GetTabRectangle(i);
                if (Tabs[i].Content == DockPane.ActiveContent)
                {
                    tabActive = Tabs[i] as TabVSCode;
                    continue;
                }
                if (rectTab.IntersectsWith(rectTabOnly))
                    DrawTab(g, Tabs[i] as TabVSCode, rectTab);
            }

            g.SetClip(rectTabStrip);
            // Subtle separator at the bottom of the document tab strip
            Color stripLineColor = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.DocStripBottomColor");
            if (stripLineColor == Color.Empty) stripLineColor = PluginCore.PluginBase.MainForm.GetThemeColor("Border.SubtleColor");
            if (stripLineColor == Color.Empty) stripLineColor = Color.FromArgb(255, 0x2E, 0x2E, 0x2E);
            using (var stripLinePen = new Pen(stripLineColor))
            {
                g.DrawLine(stripLinePen, rectTabStrip.Left, rectTabStrip.Bottom - 1,
                    rectTabStrip.Right, rectTabStrip.Bottom - 1);
            }
            g.SetClip(DrawHelper.RtlTransform(this, rectTabOnly));
            if (tabActive != null)
            {
                rectTab = GetTabRectangle(Tabs.IndexOf(tabActive));
                if (rectTab.IntersectsWith(rectTabOnly))
                    DrawTab(g, tabActive, rectTab);
            }
        }

        void DrawTabStrip_ToolWindow(Graphics g)
        {
            Rectangle rectTabStrip = TabStripRectangle;

            using (var stripPen = new Pen(ToolWindowTabActiveBorderColor))
            {
                g.DrawLine(stripPen, rectTabStrip.Left, rectTabStrip.Top,
                    rectTabStrip.Right, rectTabStrip.Top);
            }

            for (int i=0; i<Tabs.Count; i++)
                DrawTab(g, Tabs[i] as TabVSCode, GetTabRectangle(i));
        }

        Rectangle GetTabRectangle(int index)
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                return GetTabRectangle_ToolWindow(index);
            return GetTabRectangle_Document(index);
        }

        Rectangle GetTabRectangle_ToolWindow(int index)
        {
            Rectangle rectTabStrip = TabStripRectangle;

            TabVSCode tab = (TabVSCode)(Tabs[index]);
            return new Rectangle(tab.TabX, rectTabStrip.Y, tab.TabWidth, rectTabStrip.Height);
        }

        Rectangle GetTabRectangle_Document(int index)
        {
            Rectangle rectTabStrip = TabStripRectangle;
            TabVSCode tab = (TabVSCode)Tabs[index];

            return new Rectangle(tab.TabX, rectTabStrip.Y + DocumentTabGapTop, tab.TabWidth, rectTabStrip.Height - DocumentTabGapTop);
        }

        void DrawTab(Graphics g, TabVSCode tab, Rectangle rect)
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                DrawTab_ToolWindow(g, tab, rect);
            else
                DrawTab_Document(g, tab, rect);
        }

        GraphicsPath GetTabOutline(Tab tab, bool rtlTransform, bool toScreen)
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                return GetTabOutline_ToolWindow(tab, rtlTransform, toScreen);
            return GetTabOutline_Document(tab, rtlTransform, toScreen, false);
        }

        GraphicsPath GetTabOutline_ToolWindow(Tab tab, bool rtlTransform, bool toScreen)
        {
            Rectangle rect = GetTabRectangle(Tabs.IndexOf(tab));
            if (rtlTransform)
                rect = DrawHelper.RtlTransform(this, rect);
            if (toScreen)
                rect = RectangleToScreen(rect);

            return DrawHelper.GetRoundedCornerTab(new GraphicsPath(), rect, false);
        }

        GraphicsPath GetTabOutline_Document(Tab tab, bool rtlTransform, bool toScreen, bool full)
        {
            int curveSize = 6;

            string tabStyle = PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabStyle");
            if (tabStyle == "Block")
            {
                curveSize = 1;
            }

            Rectangle rect = GetTabRectangle(Tabs.IndexOf(tab));
            if (rtlTransform)
                rect = DrawHelper.RtlTransform(this, rect);
            if (toScreen)
                rect = RectangleToScreen(rect);

            if (tabStyle == "Fluent")
            {
                return FluentDrawHelper.CreateTopRoundedRect(rect, FluentCornerRadius);
            }

            GraphicsPath path = new GraphicsPath();

            if (tabStyle == "Rect")
            {
                path.AddRectangle(rect);
                return path;
            }

            // Draws the full angle piece for active content (or first tab)
            if (tab.Content == DockPane.ActiveContent || full || Tabs.IndexOf(tab) == FirstDisplayingTab)
            {
                if (RightToLeft == RightToLeft.Yes)
                {
                    path.AddLine(rect.Right, rect.Bottom, rect.Right + rect.Height / 2, rect.Bottom);
                    path.AddLine(rect.Right + rect.Height / 2, rect.Bottom, rect.Right - rect.Height / 2 + curveSize / 2, rect.Top + curveSize / 2);
                }
                else
                {
                    path.AddLine(rect.Left, rect.Bottom, rect.Left - rect.Height / 2, rect.Bottom);
                    path.AddLine(rect.Left - rect.Height / 2, rect.Bottom, rect.Left + rect.Height / 2 - curveSize / 2, rect.Top + curveSize / 2);
                }
            }
            else
            {
                if (RightToLeft == RightToLeft.Yes)
                {
                    path.AddLine(rect.Right, rect.Bottom, rect.Right, rect.Bottom - rect.Height / 2);
                    path.AddLine(rect.Right, rect.Bottom - rect.Height / 2, rect.Right - rect.Height / 2 + curveSize / 2, rect.Top + curveSize / 2);
                }
                else
                {
                    path.AddLine(rect.Left, rect.Bottom, rect.Left, rect.Bottom - rect.Height / 2);
                    path.AddLine(rect.Left, rect.Bottom - rect.Height / 2, rect.Left + rect.Height / 2 - curveSize / 2, rect.Top + curveSize / 2);
                }
            }

            if (RightToLeft == RightToLeft.Yes)
            {
                path.AddLine(rect.Right - rect.Height / 2 - curveSize / 2, rect.Top, rect.Left + curveSize / 2, rect.Top);
                path.AddArc(new Rectangle(rect.Left, rect.Top, curveSize, curveSize), 180, 90);
            }
            else
            {
                path.AddLine(rect.Left + rect.Height / 2 + curveSize / 2, rect.Top, rect.Right - curveSize / 2, rect.Top);
                path.AddArc(new Rectangle(rect.Right - curveSize, rect.Top, curveSize, curveSize), -90, 90);
            }

            if (Tabs.IndexOf(tab) != EndDisplayingTab &&
                (Tabs.IndexOf(tab) != Tabs.Count - 1 && Tabs[Tabs.IndexOf(tab) + 1].Content == DockPane.ActiveContent)
                && !full)
            {
                if (RightToLeft == RightToLeft.Yes)
                {
                    path.AddLine(rect.Left, rect.Top + curveSize / 2, rect.Left, rect.Top + rect.Height / 2);
                    path.AddLine(rect.Left, rect.Top + rect.Height / 2, rect.Left + rect.Height / 2, rect.Bottom);
                }
                else
                {
                    path.AddLine(rect.Right, rect.Top + curveSize / 2, rect.Right, rect.Top + rect.Height / 2);
                    path.AddLine(rect.Right, rect.Top + rect.Height / 2, rect.Right - rect.Height / 2, rect.Bottom);
                }
            }
            else
            {
                if (RightToLeft == RightToLeft.Yes)
                    path.AddLine(rect.Left, rect.Top + curveSize / 2, rect.Left, rect.Bottom);
                else
                    path.AddLine(rect.Right, rect.Top + curveSize / 2, rect.Right, rect.Bottom);
            }

            return path;
        }

        void DrawTab_ToolWindow(Graphics g, TabVSCode tab, Rectangle rect)
        {
            Rectangle rectIcon = new Rectangle(
                rect.X + ToolWindowImageGapLeft,
                rect.Y + rect.Height - 1 - ToolWindowImageGapBottom - ToolWindowImageHeight,
                ToolWindowImageWidth, ToolWindowImageHeight);
            Rectangle rectText = rectIcon;
            rectText.X += rectIcon.Width + ToolWindowImageGapRight;
            rectText.Width = rect.Width - rectIcon.Width - ToolWindowImageGapLeft - 
                ToolWindowImageGapRight - ToolWindowTextGapRight;

            Rectangle rectTab = DrawHelper.RtlTransform(this, rect);
            rectText = DrawHelper.RtlTransform(this, rectText);
            rectIcon = DrawHelper.RtlTransform(this, rectIcon);
            using GraphicsPath path = GetTabOutline(tab, true, false);
            if (DockPane.ActiveContent == tab.Content)
            {
                using (var fillBrush = new SolidBrush(ToolWindowActiveBackgroundColor))
                {
                    g.FillPath(fillBrush, path);
                }
                if (IsFluentTabStyle)
                {
                    Color accent = DockPanelStripRenderer.GetAccentColor("VSCodeDockPaneStrip.ToolActiveAccentColor");
                    int bar = Math.Max(2, ScaleHelper.Scale(2));
                    using (var accentBrush = new SolidBrush(accent))
                    {
                        g.FillRectangle(accentBrush, rectTab.Left + 2, rectTab.Bottom - bar, Math.Max(1, rectTab.Width - 4), bar);
                    }
                    using (var borderPen = new Pen(ToolWindowTabActiveBorderColor))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }
                else
                {
                    using (var borderPen = new Pen(ToolWindowTabActiveBorderColor))
                    {
                        g.DrawPath(borderPen, path);
                    }
                    // NICK: eliminate line between tab and content
                    RectangleF r = path.GetBounds();
                    Color color = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.ToolSeparatorColor");
                    if (color == Color.Empty) color = Color.FromArgb(240, 239, 243);
                    using (var pen = new Pen(color)) g.DrawLine(pen, r.Left + 1, r.Top, r.Right - 1, r.Top);
                }

                TextRenderer.DrawText(g, tab.Content.DockHandler.TabText, Font, rectText, ColorToolWindowActiveText, ToolWindowTextFormat);
            }
            else
            {
                Color borderColor = ToolWindowTabInactiveBorderColor;
                if (borderColor != Color.Empty)
                {
                    using var borderPen = new Pen(borderColor);
                    g.DrawPath(borderPen, path);
                }
                TextRenderer.DrawText(g, tab.Content.DockHandler.TabText, Font, rectText, ColorToolWindowInactiveText, ToolWindowTextFormat);
            }

            if (rectTab.Contains(rectIcon) && tab.Content.DockHandler.Icon != null)
                g.DrawIcon(tab.Content.DockHandler.Icon, rectIcon);
        }

        void DrawTab_Document(Graphics g, TabVSCode tab, Rectangle rect)
        {
            if (tab.TabWidth == 0)
                return;

            string tabStyle = PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabStyle");
            bool fluent = IsFluentTabStyle;
            Font textFont = fluent ? Font : BoldFont;

            // Fluent vertically centers the icon and text in the tab; the legacy
            // VSCode style pins the icon to the bottom edge of the tab.
            int iconY = fluent ? rect.Y + (rect.Height - DocumentIconHeight) / 2
                               : rect.Y + rect.Height - 1 - DocumentIconGapBottom - DocumentIconHeight;
            Rectangle rectIcon = new Rectangle(
                rect.X + DocumentIconGapLeft,
                iconY,
                DocumentIconWidth, DocumentIconHeight);
            Rectangle rectText = rectIcon;

            if (fluent)
            {
                // Span the full tab height so TextRenderer vertical-centers the text.
                rectText.Y = rect.Y;
                rectText.Height = rect.Height;
            }
            else
            {
                // Adjust text
                double scale = ScaleHelper.GetScale();
                if (scale >= 1.5)
                {
                    string tabSize = PluginCore.PluginBase.MainForm.GetThemeValue("VSCodeDockPaneStrip.TabSize");
                    if (tabSize == "Default") rectText.Y += ScaleHelper.Scale(1);
                }
                else rectText.Y += ScaleHelper.Scale(2);
                if (Font.SizeInPoints <= 8F) rectText.Y -= ScaleHelper.Scale(1);
            }

            // Reserve room for the in-tab close button so text does not slip under it
            int closeExtra = (tab == m_closeButtonTab)
                ? DocumentCloseButtonSize + DocumentCloseButtonGapText
                : 0;

            if (DockPane.DockPanel.ShowDocumentIcon)
            {
                rectText.X += rectIcon.Width + DocumentIconGapRight;
                if (!fluent)
                {
                    rectText.Y = rect.Y;
                    rectText.Height = rect.Height;
                }
                rectText.Width = rect.Width - rectIcon.Width - DocumentIconGapLeft -
                    DocumentIconGapRight - DocumentTextGapRight - closeExtra;
            }
            else
                rectText.Width = rect.Width - DocumentIconGapLeft - DocumentTextGapRight - closeExtra;

            Rectangle rectTab = DrawHelper.RtlTransform(this, rect);
            rectText = DrawHelper.RtlTransform(this, rectText);
            rectIcon = DrawHelper.RtlTransform(this, rectIcon);
            using GraphicsPath path = GetTabOutline(tab, true, false);

            Color stripColor = tab.Content.DockHandler.TabColor;
            if (stripColor.A > 0)
            {
                Color temp = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.TabStripColor");
                if (temp != Color.Empty) stripColor = temp;
            }

            string tabText = tab.MaxWidth >= rect.Width ? PathHelper.Ellipsis.Compact(tab.Content.DockHandler.TabText, textFont, rectText.Width,
                PathHelper.Ellipsis.EllipsisFormat.Path | PathHelper.Ellipsis.EllipsisFormat.Middle) : tab.Content.DockHandler.TabText;
            if (DockPane.ActiveContent == tab.Content)
            {
                Color activeBack = DocumentActiveBackgroundColor;
                using (var fillBrush = new SolidBrush(activeBack))
                {
                    if (tabStyle == "Rect") g.FillRectangle(fillBrush, rectTab);
                    else g.FillPath(fillBrush, path);
                }

                if (fluent)
                {
                    using (var borderPen = new Pen(DocumentTabActiveBorderColor))
                    {
                        if (tabStyle == "Rect") g.DrawRectangle(borderPen, rectTab.X, rectTab.Y, rectTab.Width - 1, rectTab.Height - 1);
                        else g.DrawPath(borderPen, path);
                    }
                    if (tabStyle != "Rect" && rectTab.Height > 2)
                    {
                        // Merge the active tab into the editor card surface.
                        using var mergeBrush = new SolidBrush(activeBack);
                        g.FillRectangle(mergeBrush, rectTab.Left + 1, rectTab.Bottom - 1, Math.Max(0, rectTab.Width - 2), 1);
                    }
                }
                else
                {
                    if (stripColor.A > 0)
                    {
                        using var stripBrush = new SolidBrush(stripColor);
                        Rectangle stripRect = rectTab;
                        stripRect.X = stripRect.X + stripRect.Width - 2;
                        stripRect.Height -= 1;
                        stripRect.Width = 2;
                        stripRect.Y += 1;
                        g.FillRectangle(stripBrush, stripRect);
                    }
                    // 1px accent line at top of active tab (legacy VSCode style only;
                    // the Fluent style intentionally has no top accent bar)
                    Color accentColor = DockPanelStripRenderer.GetAccentColor("VSCodeDockPaneStrip.DocActiveAccentColor");
                    using (var accentBrush = new SolidBrush(accentColor))
                    {
                        g.FillRectangle(accentBrush, rectTab.Left, rectTab.Top, rectTab.Width, 1);
                    }

                    using (var borderPen = new Pen(DocumentTabActiveBorderColor))
                    {
                        if (tabStyle == "Rect") g.DrawRectangle(borderPen, rectTab);
                        else g.DrawPath(borderPen, path);
                    }

                    Color sepColor = PluginCore.PluginBase.MainForm.GetThemeColor("VSCodeDockPaneStrip.TabSeparatorColor");
                    RectangleF r = path.GetBounds();
                    float right = stripColor.A == 0 ? r.Right - 1 : r.Right - 3;

                    if (sepColor == Color.Empty)
                    {
                        if (PluginCore.PluginBase.Settings.UseSystemColors)
                        {
                            sepColor = SystemColors.ControlLight;
                        }
                        else sepColor = Color.FromArgb(240, 239, 243);
                    }

                    using (var pen = new Pen(sepColor))
                    {
                        if (tabStyle == "Rect") g.DrawLine(pen, rectTab.Left + 2, rectTab.Bottom - 1, right, rectTab.Bottom - 1);
                        else g.DrawLine(pen, r.Left + 2, r.Bottom - 1, right, r.Bottom - 1);
                    }
                }

                if (fluent)
                {
                    TextRenderer.DrawText(g, tabText, Font, rectText, ColorDocumentActiveText, DocumentTextFormat);
                }
                else if (DockPane.IsActiveDocumentPane)
                {
                    TextRenderer.DrawText(g, tabText, BoldFont, rectText, ColorDocumentActiveText, DocumentTextFormat);
                }
                else TextRenderer.DrawText(g, tabText, Font, rectText, ColorDocumentInactiveText, DocumentTextFormat);
            }
            else
            {
                Color inactiveBack = DocumentInactiveBackgroundColor;
                using (var fillBrush = new SolidBrush(inactiveBack))
                {
                    if (tabStyle == "Rect") g.FillRectangle(fillBrush, rectTab);
                    else g.FillPath(fillBrush, path);
                }

                if (fluent)
                {
                    int index = Tabs.IndexOf(tab);
                    bool nextIsActive = index >= 0 && index + 1 < Tabs.Count && Tabs[index + 1].Content == DockPane.ActiveContent;
                    if (!nextIsActive && rectTab.Width > 0)
                    {
                        Color separatorColor = DocumentTabInactiveBorderColor;
                        if (separatorColor != Color.Empty)
                        {
                            int topInset = Math.Min(FluentCornerRadius, rectTab.Height / 2);
                            using var separatorPen = new Pen(separatorColor);
                            g.DrawLine(separatorPen, rectTab.Right - 1, rectTab.Top + topInset, rectTab.Right - 1, rectTab.Bottom - 1);
                        }
                    }
                }
                else
                {
                    if (stripColor.A > 0)
                    {
                        using var stripBrush = new SolidBrush(stripColor);
                        Rectangle stripRect = rectTab;
                        stripRect.X = stripRect.X + stripRect.Width - 2;
                        stripRect.Height -= 2;
                        stripRect.Width = 2;
                        stripRect.Y += 1;
                        g.FillRectangle(stripBrush, stripRect);
                    }
                    using (var borderPen = new Pen(DocumentTabInactiveBorderColor))
                    {
                        if (tabStyle == "Rect") g.DrawRectangle(borderPen, rectTab);
                        else g.DrawPath(borderPen, path);
                    }
                }

                TextRenderer.DrawText(g, tabText, Font, rectText, ColorDocumentInactiveText, DocumentTextFormat);
            }

            if (rectTab.Contains(rectIcon) && DockPane.DockPanel.ShowDocumentIcon && tab.Content.DockHandler.Icon != null)
                g.DrawIcon(tab.Content.DockHandler.Icon, rectIcon);
        }

        Rectangle TabStripRectangle
        {
            get
            {
                if (Appearance == DockPane.AppearanceStyle.Document)
                    return TabStripRectangle_Document;
                return TabStripRectangle_ToolWindow;
            }
        }

        Rectangle TabStripRectangle_ToolWindow
        {
            get
            {
                Rectangle rect = ClientRectangle;
                return new Rectangle(rect.X, rect.Top + ToolWindowStripGapTop, rect.Width, rect.Height - ToolWindowStripGapTop - ToolWindowStripGapBottom);
            }
        }

        Rectangle TabStripRectangle_Document
        {
            get
            {
                Rectangle rect = ClientRectangle;
                // NICK: don't use ToolStripGap here!!
                return new Rectangle(rect.X, rect.Top + DocumentStripGapTop, rect.Width, rect.Height - DocumentStripGapTop);// - ToolWindowStripGapBottom);
            }
        }

        Rectangle TabsRectangle
        {
            get 
            {
                if (Appearance == DockPane.AppearanceStyle.ToolWindow)
                    return TabStripRectangle;

                Rectangle rectWindow = TabStripRectangle;
                int x = rectWindow.X;
                int y = rectWindow.Y;
                int width = rectWindow.Width;
                int height = rectWindow.Height;

                x += DocumentTabGapLeft;
                width -= DocumentTabGapLeft + 
                        DocumentTabGapRight +
                        DocumentButtonGapRight +
                        ButtonClose.Width +
                        ButtonWindowList.Width +
                        2 * DocumentButtonGapBetween;

                return new Rectangle(x, y, width, height);
            }
        }

        readonly ContextMenuStrip m_selectMenu;
        ContextMenuStrip SelectMenu => m_selectMenu;

        void WindowList_Click(object sender, EventArgs e)
        {
            int x = 0;
            int y = ButtonWindowList.Location.Y + ButtonWindowList.Height;

            List<Tab> tabs = new List<Tab>(Tabs);
            tabs.Sort((a, b) => string.CompareOrdinal(a.Content.DockHandler.TabText, b.Content.DockHandler.TabText));
            
            SelectMenu.Items.Clear();
            foreach (TabVSCode tab in tabs)
            {
                IDockContent content = tab.Content;
                ToolStripItem item = SelectMenu.Items.Add(content.DockHandler.TabText, content.DockHandler.Icon.ToBitmap());
                item.Tag = tab.Content;
                item.MouseUp += ContextMenuItem_Up;
            }
            SelectMenu.Show(ButtonWindowList, x, y);
        }

        static readonly Action<ToolStrip, int> ScrollInternal
            = (Action<ToolStrip, int>)Delegate.CreateDelegate(typeof(Action<ToolStrip, int>),
                typeof(ToolStrip).GetMethod("ScrollInternal",
                    System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance));

        static readonly Action<ToolStripDropDownMenu> UpdateScrollButtonStatus
            = (Action<ToolStripDropDownMenu>)Delegate.CreateDelegate(typeof(Action<ToolStripDropDownMenu>),
                typeof(ToolStripDropDownMenu).GetMethod("UpdateScrollButtonStatus",
                    System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance));

        void ContextMenu_MouseWheel(object sender, MouseEventArgs e)
        {
            /* Default size, can it be changed? if so we can get it with:
            ((ToolStripItem)typeof(ToolStripDropDownMenu).GetProperty ("DownScrollButton", 
                 System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance ).GetValue(ts, null)).
                 GetPreferredSize(Size.Empty).Height
            */
            const int scrollButtonHeight = 9;

            var ts = (ContextMenuStrip)sender;
            int delta = e.Delta;
            if (ts.Items.Count == 0)
                return;
            var firstItem = ts.Items[0];
            var lastItem = ts.Items[ts.Items.Count - 1];
            if (lastItem.Bounds.Bottom < ts.Height && firstItem.Bounds.Top > 0)
                return;
            delta = delta switch
            {
                < 0 when firstItem.Bounds.Top - delta > scrollButtonHeight => firstItem.Bounds.Top - scrollButtonHeight,
                > 0 when delta > lastItem.Bounds.Bottom - ts.Height + scrollButtonHeight * 2 => lastItem.Bounds.Bottom -
                    ts.Height + scrollButtonHeight * 2,
                _ => -4
            };
            if (delta != 0)
            {
                ScrollInternal(ts, delta);
                UpdateScrollButtonStatus(ts);
            }
        }

        void ContextMenuItem_Up(object sender, MouseEventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            if (item != null)
            {
                IDockContent content = (IDockContent)item.Tag;
                if (e.Button == MouseButtons.Middle) content.DockHandler.Close();
                else DockPane.ActiveContent = content;
                SelectMenu.Hide();
            }
        }

        void SetInertButtons()
        {
            if (Appearance == DockPane.AppearanceStyle.ToolWindow)
            {
                if (m_buttonClose != null)
                    m_buttonClose.Left = -m_buttonClose.Width;

                if (m_buttonWindowList != null)
                    m_buttonWindowList.Left = -m_buttonWindowList.Width;
            }
            else
            {
                bool showCloseButton = DockPane.ActiveContent?.DockHandler.CloseButton ?? true;
                ButtonClose.Enabled = showCloseButton;
                ButtonClose.RefreshChanges();
                ButtonWindowList.RefreshChanges();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            if (Appearance != DockPane.AppearanceStyle.Document)
            {
                base.OnLayout(levent);
                return;
            }

            Rectangle rectTabStrip = TabStripRectangle;

            // Set position and size of the buttons
            int height = rectTabStrip.Height - DocumentButtonGapTop - DocumentButtonGapBottom;
            height = Math.Min(Math.Max(ScaleHelper.Scale(16), height), ScaleHelper.Scale(24));
            int buttonWidth = height;
            int buttonHeight = height;
            Size buttonSize = new Size(buttonWidth, buttonHeight);

            int x = rectTabStrip.X + rectTabStrip.Width - DocumentTabGapLeft
                - DocumentButtonGapRight - buttonWidth;
            int y = rectTabStrip.Y + DocumentButtonGapTop;

            // For Document panes the close button lives inside its tab; the spot below
            // is only a fallback that OnRefreshChanges/UpdateCloseButton replaces.
            Point point = new Point(x - 1, y);
            ButtonClose.Bounds = DrawHelper.RtlTransform(this, new Rectangle(point, buttonSize));
            point.Offset(-(DocumentButtonGapBetween + buttonWidth), 0);
            ButtonWindowList.Bounds = DrawHelper.RtlTransform(this, new Rectangle(point, buttonSize));

            // Button was moved: force it to be (re)placed inside its tab
            m_closeButtonTab = null;
            OnRefreshChanges();

            base.OnLayout (levent);
        }

        void Close_Click(object sender, EventArgs e)
        {
            // The button lives inside its own tab: close that tab's content.
            TabVSCode tab = m_closeButtonTab;
            if (tab != null && tab.Content != null)
            {
                tab.Content.DockHandler.Close();
                return;
            }
            DockPane.CloseActiveContent();
        }

        protected internal override int HitTest(Point ptMouse)
        {
            if (!TabsRectangle.Contains(ptMouse))
                return -1;

            foreach (Tab tab in Tabs)
            {
                using GraphicsPath path = GetTabOutline(tab, true, false);
                if (path.IsVisible(ptMouse))
                    return Tabs.IndexOf(tab);
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            // OnMouseHover only fires after the cursor dwells; react on every move
            // so the in-tab close button follows the pointer immediately.
            if (Appearance != DockPane.AppearanceStyle.Document)
                return;

            int index = HitTest(e.Location);
            TabVSCode tab = (index >= 0) ? Tabs[index] as TabVSCode : null;
            if (!ReferenceEquals(tab, m_hoverTab))
            {
                m_hoverTab = tab;
                UpdateCloseButton();
            }
        }

        protected override void OnMouseHover(EventArgs e)
        {
            int index = HitTest(PointToClient(MousePosition));
            string toolTip = string.Empty;

            base.OnMouseHover(e);

            if (index != -1)
            {
                TabVSCode tab = Tabs[index] as TabVSCode;
                if (!string.IsNullOrEmpty(tab.Content.DockHandler.ToolTipText))
                    toolTip = tab.Content.DockHandler.ToolTipText;
                else if (tab.MaxWidth > tab.TabWidth)
                    toolTip = tab.Content.DockHandler.TabText;
            }

            if (m_toolTip.GetToolTip(this) != toolTip)
            {
                m_toolTip.Active = false;
                m_toolTip.SetToolTip(this, toolTip);
                m_toolTip.Active = true;
            }

            m_hoverTab = index != -1 ? Tabs[index] as TabVSCode : null;
            UpdateCloseButton();

            // requires further tracking of mouse hover behavior,
            ResetMouseEventArgs();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);

            // Moving onto the in-tab close button (a child control) also leaves
            // the strip; keep the button on its tab instead of bouncing back.
            if (m_buttonClose != null && m_buttonClose.Bounds.Contains(PointToClient(Control.MousePosition)))
                return;

            m_hoverTab = null;
            UpdateCloseButton();
        }

        protected override void OnRightToLeftChanged(EventArgs e)
        {
            base.OnRightToLeftChanged(e);
            PerformLayout();
        }

        // HACK: middle click document closing
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)Win32.Msgs.WM_MBUTTONDOWN)
            {
                int index = HitTest();
                if (index != -1)
                {
                    if (Tabs[index].Content.DockHandler.Content.GetType().ToString() == "FlashDevelop.Docking.TabbedDocument")
                    {
                        Tabs[index].Content.DockHandler.Close();
                        return;
                    }
                }
            }
            base.WndProc(ref m);
        }
    }
}
