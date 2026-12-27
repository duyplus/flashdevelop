using PluginCore;
using PluginCore.Helpers;
using PluginCore.Managers;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace FlashDevelop.Managers
{
    internal class ThemeManager
    {
        /// <summary>
        /// Dictionary containing the loaded theme values
        /// </summary>
        static readonly Dictionary<string, string> valueMap = new Dictionary<string, string>();

        static readonly Dictionary<string, Color> colorCache = new Dictionary<string, Color>();
        static readonly Dictionary<Type, Dictionary<string, PropertyInfo>> propertyCache = new Dictionary<Type, Dictionary<string, PropertyInfo>>();

        static readonly string[] BasicColorProps =
        {
            "BackColor", "ForeColor", "BackgroundColor", "ActiveLinkColor", "DisabledLinkColor",
            "LinkColor", "BorderColor", "ActiveForeColor", "DisabledTextColor", "DisabledBorderColor",
            "CurrentPositionColor", "DisabledBackColor", "GridLineColor", "HotForeColor", "HotArrowColor",
            "ActiveArrowColor", "ArrowColor"
        };

        static readonly string[] PropertyGridColorProps =
        {
            "ViewBackColor", "ViewForeColor", "ViewBorderColor", "HelpBackColor", "HelpForeColor",
            "HelpBorderColor", "CategoryForeColor", "CategorySplitterColor", "CommandsBackColor",
            "CommandsActiveLinkColor", "CommandsDisabledLinkColor", "CommandsForeColor", "CommandsLinkColor",
            "LineColor"
        };

        /// <summary>
        /// Gets a value entry from the config.
        /// </summary>
        public static string GetThemeValue(string id) => valueMap.TryGetValue(id, out var result) ? result : null;

        /// <summary>
        /// Gets a color entry from the config.
        /// </summary>
        public static Color GetThemeColor(string id)
        {
            if (colorCache.TryGetValue(id, out var cached)) return cached;
            Color color;
            try
            {
                var value = GetThemeValue(id);
                color = value is null ? Color.Empty : ColorTranslator.FromHtml(value);
            }
            catch
            {
                color = Color.Empty;
            }
            colorCache[id] = color;
            return color;
        }

        /// <summary>
        /// Loads and applies the theme to MainForm.
        /// </summary>
        public static void LoadTheme(string file)
        {
            try
            {
                if (!File.Exists(file)) return;
                LoadThemeValues(File.ReadAllLines(file));
                var currentFile = Path.GetFullPath(Path.Combine(PathHelper.ThemesDir, "CURRENT"));
                var themeFile = Path.GetFullPath(file);
                if (!string.Equals(themeFile, currentFile, StringComparison.OrdinalIgnoreCase))
                    File.Copy(themeFile, currentFile, true);
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        internal static void LoadThemeValues(IEnumerable<string> lines)
        {
            valueMap.Clear();
            colorCache.Clear();
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.Length < 2 || line.StartsWith('#')) continue;
                var entry = line.Split(new[] { '=' }, 2);
                if (entry.Length < 2) continue;
                valueMap[entry[0]] = entry[1];
            }
        }

        static PropertyInfo GetPropertyCached(Type type, string propName)
        {
            if (!propertyCache.TryGetValue(type, out var props))
            {
                props = new Dictionary<string, PropertyInfo>();
                propertyCache[type] = props;
            }
            if (!props.TryGetValue(propName, out var prop))
            {
                prop = type.GetProperty(propName);
                props[propName] = prop;
            }
            return prop;
        }

        /// <summary>
        /// Sets the use theme setting also to children
        /// </summary>
        public static void SetUseTheme(object obj, bool use)
        {
            try
            {
                switch (obj)
                {
                    case ListView view:
                        foreach (ListViewItem item in view.Items)
                        {
                            SetUseTheme(item, use);
                        }
                        break;
                    case TreeView view:
                        foreach (TreeNode item in view.Nodes)
                        {
                            SetUseTheme(item, use);
                        }
                        break;
                    case MenuStrip view:
                        foreach (ToolStripItem item in view.Items)
                        {
                            SetUseTheme(item, use);
                        }
                        break;
                    case ToolStripMenuItem view:
                        foreach (ToolStripItem item in view.DropDownItems)
                        {
                            SetUseTheme(item, use);
                        }
                        break;
                    case Control view:
                        foreach (Control item in view.Controls)
                        {
                            SetUseTheme(item, use);
                        }
                        break;
                }
                var info = GetPropertyCached(obj.GetType(), "UseTheme");
                if (info != null && info.CanWrite)
                {
                    if (info.CanRead && Equals(info.GetValue(obj, null), use)) return;
                    info.SetValue(obj, use, null);
                }
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        /// <summary>
        /// Walks the control tree and applies basic theme colors without firing
        /// ApplyTheme events, AfterTheming callbacks, or forcing a repaint.
        /// Used before the first frame is shown so docked panels don't flash white.
        /// </summary>
        public static void PreThemeControls(object obj)
        {
            try
            {
                switch (obj)
                {
                    case ListView view:
                        foreach (ListViewItem item in view.Items) PreThemeControls(item);
                        break;
                    case TreeView view:
                        foreach (TreeNode item in view.Nodes) PreThemeControls(item);
                        break;
                    case MenuStrip view:
                        foreach (ToolStripItem item in view.Items) PreThemeControls(item);
                        break;
                    case ToolStripMenuItem view:
                        foreach (ToolStripItem item in view.DropDownItems) PreThemeControls(item);
                        break;
                    case Control view:
                        foreach (Control item in view.Controls) PreThemeControls(item);
                        break;
                }
                ThemeControl(obj);
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        /// <summary>
        /// Walks the control tree down and themes all controls.
        /// </summary>
        public static void WalkControls(object obj, bool refresh = true)
        {
            try
            {
                switch (obj)
                {
                    case ListView view:
                        foreach (ListViewItem item in view.Items)
                        {
                            WalkControls(item);
                        }
                        break;
                    case TreeView view:
                        foreach (TreeNode item in view.Nodes)
                        {
                            WalkControls(item);
                        }
                        break;
                    case MenuStrip view:
                        foreach (ToolStripItem item in view.Items)
                        {
                            WalkControls(item);
                        }
                        break;
                    case ToolStripMenuItem view:
                        foreach (ToolStripItem item in view.DropDownItems)
                        {
                            WalkControls(item);
                        }
                        break;
                    case Control view:
                        foreach (Control item in view.Controls)
                        {
                            WalkControls(item);
                        }
                        break;
                }
                ThemeControl(obj);
                switch (obj)
                {
                    case IThemeHandler handler:
                        handler.AfterTheming();
                        break;
                    case MainForm _:
                        Globals.MainForm.ApplyShellThemeColors();
                        var ne = new NotifyEvent(EventType.ApplyTheme);
                        EventManager.DispatchEvent(PluginBase.MainForm, ne);
                        Globals.MainForm.AdjustAllImages();
                        if (refresh) Globals.MainForm.Refresh();
                        break;
                }
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        /// <summary>
        /// Applies the theme colors to the control.
        /// </summary>
        public static void ThemeControl(object obj) => ThemeControl(obj, obj.GetType());

        /// <summary>
        /// Applies theme colors to the control based on type.
        /// </summary>
        static void ThemeControl(object obj, Type type)
        {
            try
            {
                // Apply colors of base type before applying for this type
                bool useIn = GetThemeValue("ThemeManager.UseInheritance") == "True";
                if (useIn && type.BaseType != null) ThemeControl(obj, type.BaseType);
                string name = ThemeHelper.GetFilteredTypeName(type);
                // Apply all basic style settings
                foreach (var propName in BasicColorProps)
                {
                    ApplyPropColor(obj, type, name, propName);
                }
                // Set border style from border style key
                var bstyle = GetPropertyCached(type, nameof(BorderStyle));
                if (bstyle != null && bstyle.CanWrite && (GetThemeValue("ThemeManager.ForceBorderStyle") == "True" || (BorderStyle)bstyle.GetValue(obj) != BorderStyle.None))
                {
                    var style = GetThemeValue(name + ".BorderStyle");
                    switch (style)
                    {
                        case nameof(BorderStyle.None):
                            bstyle.SetValue(obj, BorderStyle.None, null);
                            break;
                        case nameof(BorderStyle.Fixed3D):
                            bstyle.SetValue(obj, BorderStyle.Fixed3D, null);
                            break;
                        case nameof(BorderStyle.FixedSingle):
                            bstyle.SetValue(obj, BorderStyle.FixedSingle, null);
                            break;
                    }
                }
                // Set flat style from flat style key
                var fstyle = GetPropertyCached(type, nameof(FlatStyle));
                if (fstyle != null && fstyle.CanWrite)
                {
                    string style = GetThemeValue(name + ".FlatStyle");
                    switch (style)
                    {
                        case nameof(FlatStyle.Flat):
                            if (!Equals(fstyle.GetValue(obj, null), FlatStyle.Flat)) fstyle.SetValue(obj, FlatStyle.Flat, null);
                            break;
                        case nameof(FlatStyle.Popup):
                            if (!Equals(fstyle.GetValue(obj, null), FlatStyle.Popup)) fstyle.SetValue(obj, FlatStyle.Popup, null);
                            break;
                        case nameof(FlatStyle.System):
                            if (!Equals(fstyle.GetValue(obj, null), FlatStyle.System)) fstyle.SetValue(obj, FlatStyle.System, null);
                            break;
                        case nameof(FlatStyle.Standard):
                            if (!Equals(fstyle.GetValue(obj, null), FlatStyle.Standard)) fstyle.SetValue(obj, FlatStyle.Standard, null);
                            break;
                    }
                }
                switch (obj)
                {
                    // Control specific style assignments
                    case Button control:
                        if (GetThemeValue("Button.FlatStyle") == "Flat")
                        {
                            var color = GetThemeColor("Button.BorderColor");
                            if (color != Color.Empty) control.FlatAppearance.BorderColor = color;
                            color = GetThemeColor("Button.CheckedBackColor");
                            if (color != Color.Empty) control.FlatAppearance.CheckedBackColor = color;
                            color = GetThemeColor("Button.MouseDownBackColor");
                            if (color != Color.Empty) control.FlatAppearance.MouseDownBackColor = color;
                            color = GetThemeColor("Button.MouseOverBackColor");
                            if (color != Color.Empty) control.FlatAppearance.MouseOverBackColor = color;
                        }
                        break;
                    case CheckBox control:
                        if (GetThemeValue("CheckBox.FlatStyle") == "Flat")
                        {
                            var color = GetThemeColor("CheckBox.BorderColor");
                            if (color != Color.Empty) control.FlatAppearance.BorderColor = color;
                            color = GetThemeColor("CheckBox.CheckedBackColor");
                            if (color != Color.Empty) control.FlatAppearance.CheckedBackColor = color;
                            color = GetThemeColor("CheckBox.MouseDownBackColor");
                            if (color != Color.Empty) control.FlatAppearance.MouseDownBackColor = color;
                            color = GetThemeColor("CheckBox.MouseOverBackColor");
                            if (color != Color.Empty) control.FlatAppearance.MouseOverBackColor = color;
                        }
                        break;
                    case PropertyGrid control:
                        var gridType = control.GetType();
                        foreach (var propName in PropertyGridColorProps)
                        {
                            ApplyPropColor(control, gridType, "PropertyGrid", propName);
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        /// <summary>
        /// Apply property color if defined and property is available
        /// </summary>
        static void ApplyPropColor(object obj, Type type, string typeName, string propName)
        {
            var color = GetThemeColor(typeName + "." + propName);
            if (color.IsEmpty) return;
            var prop = GetPropertyCached(type, propName);
            if (prop is null || !prop.CanWrite) return;
            if (prop.CanRead && Equals(prop.GetValue(obj, null), color)) return;
            prop.SetValue(obj, color, null);
        }
    }
}