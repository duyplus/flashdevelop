using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using FlashDevelop.Settings;
using PluginCore;
using PluginCore.Helpers;
using PluginCore.Localization;
using PluginCore.Managers;
using ScintillaNet;

namespace FlashDevelop.Managers
{
    class ButtonManager
    {
        internal enum FlagActionKind
        {
            None, Check, Uncheck, Enable, Disable, Visible, Invisible
        }

        internal enum FlagKind
        {
            Unknown,
            IsEditable, IsSplitted, IsModified, IsUntitled, HasBookmarks, IsAloneInPane,
            HasModified, HasClosedDocs, ProcessIsRunning, StandaloneMode, MultiInstanceMode,
            IsFullScreen, IsOnlyInstance, TracksBoolean,
            CanUndo, CanRedo, CanPaste, HasSelection, SaveBOM, IsUnicode,
            SyntaxIs, DistroIs, IsActiveSyntax, IsActiveEncoding, IsActiveEOL, IsDefaultEncoding
        }

        internal readonly struct ParsedFlag
        {
            public readonly FlagActionKind Action;
            public readonly FlagKind Kind;
            public readonly bool Negated;
            public readonly string Argument;

            public ParsedFlag(FlagActionKind action, FlagKind kind, bool negated, string argument)
            {
                Action = action;
                Kind = kind;
                Negated = negated;
                Argument = argument;
            }
        }

        static readonly Dictionary<string, ParsedFlag[]> parsedFlagCache = new Dictionary<string, ParsedFlag[]>(StringComparer.Ordinal);
        static readonly object parsedFlagCacheLock = new object();

        /// <summary>
        /// Updates the flagged buttons
        /// </summary>
        public static void UpdateFlaggedButtons()
        {
            var mainForm = PluginBase.MainForm;
            var document = mainForm?.CurrentDocument;
            if (document is null) return;
            FlagEvaluationContext context = null;
            foreach (var item in StripBarManager.Items)
            {
                if (!(item?.Tag is ItemData itemData)) continue;
                var rawFlags = itemData.Flags;
                if (string.IsNullOrEmpty(rawFlags)) continue;
                var parsed = GetParsedFlags(rawFlags);
                if (parsed.Length == 0) continue;
                context ??= new FlagEvaluationContext(mainForm, document);
                var index = 0;
                while (index < parsed.Length)
                {
                    var action = parsed[index].Action;
                    var value = true;
                    while (index < parsed.Length && parsed[index].Action == action)
                    {
                        if (value && !EvaluateFlagCondition(parsed[index], itemData, context)) value = false;
                        index++;
                    }
                    if (action != FlagActionKind.None) ApplyFlagAction(item, action, value);
                }
            }
        }

        internal static ParsedFlag[] GetParsedFlags(string rawFlags)
        {
            if (string.IsNullOrEmpty(rawFlags)) return Array.Empty<ParsedFlag>();
            lock (parsedFlagCacheLock)
            {
                if (parsedFlagCache.TryGetValue(rawFlags, out var cached)) return cached;
            }
            var parsed = ParseFlags(rawFlags);
            lock (parsedFlagCacheLock)
            {
                parsedFlagCache[rawFlags] = parsed;
            }
            return parsed;
        }

        internal static ParsedFlag[] ParseFlags(string rawFlags)
        {
            if (string.IsNullOrEmpty(rawFlags)) return Array.Empty<ParsedFlag>();
            var parts = rawFlags.Split('+');
            var result = new List<ParsedFlag>();
            foreach (var part in parts)
            {
                if (string.IsNullOrEmpty(part)) continue;
                var colonIndex = part.IndexOf(':');
                if (colonIndex <= 0 || !TryParseActionKind(part.Substring(0, colonIndex), out var partAction)) continue;
                var conditionsPart = part.Substring(colonIndex + 1);
                var added = false;
                foreach (var rawCondition in conditionsPart.Split('|'))
                {
                    var condition = rawCondition.Trim();
                    if (condition.Length == 0) continue;
                    var nestedColon = condition.IndexOf(':');
                    if (nestedColon > 0 && TryParseActionKind(condition.Substring(0, nestedColon), out _))
                    {
                        condition = condition.Substring(nestedColon + 1).Trim();
                        if (condition.Length == 0) continue;
                    }
                    var negated = false;
                    if (condition.StartsWith("!", StringComparison.Ordinal))
                    {
                        negated = true;
                        condition = condition.Substring(1);
                    }
                    string argument = null;
                    FlagKind kind;
                    var question = condition.IndexOf('?');
                    if (question > 0)
                    {
                        var name = condition.Substring(0, question);
                        argument = condition.Substring(question + 1);
                        if (argument.IndexOf('?') >= 0) kind = FlagKind.Unknown;
                        else if (name == "SyntaxIs") kind = FlagKind.SyntaxIs;
                        else if (name == "DistroIs") kind = FlagKind.DistroIs;
                        else kind = FlagKind.Unknown;
                    }
                    else kind = ParseFlagKind(condition);
                    result.Add(new ParsedFlag(partAction, kind, negated, argument));
                    added = true;
                }
                if (!added) result.Add(new ParsedFlag(partAction, FlagKind.Unknown, false, null));
            }
            return result.ToArray();
        }

        static bool TryParseActionKind(string prefix, out FlagActionKind action)
        {
            switch (prefix)
            {
                case "Check": action = FlagActionKind.Check; return true;
                case "Uncheck": action = FlagActionKind.Uncheck; return true;
                case "Enable": action = FlagActionKind.Enable; return true;
                case "Disable": action = FlagActionKind.Disable; return true;
                case "Visible": action = FlagActionKind.Visible; return true;
                case "Invisible": action = FlagActionKind.Invisible; return true;
                default: action = FlagActionKind.None; return false;
            }
        }

        static FlagKind ParseFlagKind(string name)
        {
            switch (name)
            {
                case "IsEditable": return FlagKind.IsEditable;
                case "IsSplitted": return FlagKind.IsSplitted;
                case "IsModified": return FlagKind.IsModified;
                case "IsUntitled": return FlagKind.IsUntitled;
                case "HasBookmarks": return FlagKind.HasBookmarks;
                case "IsAloneInPane": return FlagKind.IsAloneInPane;
                case "HasModified": return FlagKind.HasModified;
                case "HasClosedDocs": return FlagKind.HasClosedDocs;
                case "ProcessIsRunning": return FlagKind.ProcessIsRunning;
                case "StandaloneMode": return FlagKind.StandaloneMode;
                case "MultiInstanceMode": return FlagKind.MultiInstanceMode;
                case "IsFullScreen": return FlagKind.IsFullScreen;
                case "IsOnlyInstance": return FlagKind.IsOnlyInstance;
                case "TracksBoolean": return FlagKind.TracksBoolean;
                case "CanUndo": return FlagKind.CanUndo;
                case "CanRedo": return FlagKind.CanRedo;
                case "CanPaste": return FlagKind.CanPaste;
                case "HasSelection": return FlagKind.HasSelection;
                case "SaveBOM": return FlagKind.SaveBOM;
                case "IsUnicode": return FlagKind.IsUnicode;
                case "IsActiveSyntax": return FlagKind.IsActiveSyntax;
                case "IsActiveEncoding": return FlagKind.IsActiveEncoding;
                case "IsActiveEOL": return FlagKind.IsActiveEOL;
                case "IsDefaultEncoding": return FlagKind.IsDefaultEncoding;
                default: return FlagKind.Unknown;
            }
        }

        static bool IsSciCondition(FlagKind kind)
        {
            switch (kind)
            {
                case FlagKind.CanUndo:
                case FlagKind.CanRedo:
                case FlagKind.CanPaste:
                case FlagKind.HasSelection:
                case FlagKind.SaveBOM:
                case FlagKind.IsUnicode:
                case FlagKind.SyntaxIs:
                case FlagKind.DistroIs:
                case FlagKind.IsActiveSyntax:
                case FlagKind.IsActiveEncoding:
                case FlagKind.IsActiveEOL:
                case FlagKind.IsDefaultEncoding:
                    return true;
                default:
                    return false;
            }
        }

        static bool EvaluateFlagCondition(ParsedFlag flag, ItemData itemData, FlagEvaluationContext context)
        {
            var kind = flag.Kind;
            if (kind == FlagKind.Unknown) return true;
            if (context.Sci == null && IsSciCondition(kind)) return true;
            if (kind == FlagKind.IsOnlyInstance)
            {
                var count = context.MainForm.GetInstanceCount();
                return flag.Negated ? count != 1 : count <= 1;
            }
            if (kind == FlagKind.TracksBoolean)
            {
                var tracked = (bool)((SettingObject)PluginBase.Settings).GetValue(itemData.Tag);
                return flag.Negated ? !tracked : tracked;
            }
            bool result;
            switch (kind)
            {
                case FlagKind.IsEditable: result = context.IsEditable; break;
                case FlagKind.IsSplitted: result = context.IsSplitted; break;
                case FlagKind.IsModified: result = context.IsModified; break;
                case FlagKind.IsUntitled: result = context.IsUntitled; break;
                case FlagKind.HasBookmarks: result = context.HasBookmarks; break;
                case FlagKind.IsAloneInPane: result = context.IsAloneInPane; break;
                case FlagKind.HasModified: result = context.HasModified; break;
                case FlagKind.HasClosedDocs: result = context.HasClosedDocs; break;
                case FlagKind.ProcessIsRunning: result = context.ProcessIsRunning; break;
                case FlagKind.StandaloneMode: result = context.StandaloneMode; break;
                case FlagKind.MultiInstanceMode: result = context.MultiInstanceMode; break;
                case FlagKind.IsFullScreen: result = context.IsFullScreen; break;
                case FlagKind.CanUndo: result = context.CanUndo; break;
                case FlagKind.CanRedo: result = context.CanRedo; break;
                case FlagKind.CanPaste: result = context.CanPaste; break;
                case FlagKind.HasSelection: result = context.HasSelection; break;
                case FlagKind.SaveBOM: result = context.SaveBOM; break;
                case FlagKind.IsUnicode: result = context.IsUnicode; break;
                case FlagKind.SyntaxIs: result = flag.Argument != null && flag.Argument == context.ActiveSyntaxUpper; break;
                case FlagKind.DistroIs: result = flag.Argument != null && flag.Argument == DistroConfig.DISTRIBUTION_NAME; break;
                case FlagKind.IsActiveSyntax: result = itemData.Tag == context.ConfigurationLanguage; break;
                case FlagKind.IsActiveEncoding: result = itemData.Tag == context.ActiveEncodingTag; break;
                case FlagKind.IsActiveEOL: result = itemData.Tag == context.ActiveEolTag; break;
                case FlagKind.IsDefaultEncoding: result = context.IsDefaultEncoding; break;
                default: return true;
            }
            return flag.Negated ? !result : result;
        }

        sealed class FlagEvaluationContext
        {
            public readonly IMainForm MainForm;
            public readonly ScintillaControl Sci;
            public readonly bool IsEditable, IsSplitted, IsModified, IsUntitled, HasBookmarks, IsAloneInPane;
            public readonly bool HasModified, HasClosedDocs, ProcessIsRunning, StandaloneMode, MultiInstanceMode, IsFullScreen;
            public readonly bool CanUndo, CanRedo, CanPaste, HasSelection, SaveBOM, IsUnicode, IsDefaultEncoding;
            public readonly string ConfigurationLanguage;
            public readonly string ActiveSyntaxUpper;
            public readonly string ActiveEncodingTag;
            public readonly string ActiveEolTag;

            public FlagEvaluationContext(IMainForm mainForm, ITabbedDocument document)
            {
                MainForm = mainForm;
                IsEditable = document.IsEditable;
                IsSplitted = document.IsSplitted;
                IsModified = document.IsModified;
                IsUntitled = document.IsUntitled;
                HasBookmarks = document.HasBookmarks;
                IsAloneInPane = (mainForm as MainForm)?.IsDocumentAloneInPane(document) ?? document.IsAloneInPane;
                HasModified = (mainForm as MainForm)?.HasAnyModifiedDocument() ?? mainForm.HasModifiedDocuments;
                HasClosedDocs = OldTabsManager.OldTabs.Count > 0;
                ProcessIsRunning = mainForm.ProcessIsRunning;
                StandaloneMode = mainForm.StandaloneMode;
                MultiInstanceMode = mainForm.MultiInstanceMode;
                IsFullScreen = mainForm.IsFullScreen;
                Sci = document.SciControl;
                if (Sci != null)
                {
                    var codepage = Sci.Encoding.CodePage;
                    CanUndo = Sci.CanUndo;
                    CanRedo = Sci.CanRedo;
                    CanPaste = Sci.CanPaste;
                    HasSelection = Sci.SelTextSize > 0;
                    SaveBOM = Sci.SaveBOM;
                    IsUnicode = ScintillaManager.IsUnicode(codepage);
                    ConfigurationLanguage = Sci.ConfigurationLanguage ?? string.Empty;
                    ActiveSyntaxUpper = ConfigurationLanguage.ToUpper();
                    var activeEncoding = codepage == Encoding.Default.CodePage ? 0 : codepage;
                    ActiveEncodingTag = activeEncoding.ToString();
                    ActiveEolTag = Sci.EOLMode.ToString();
                    IsDefaultEncoding = codepage == Encoding.Default.CodePage;
                }
            }
        }

        /// <summary>
        /// Checks the flagged CommandBar item
        /// </summary>
        public static bool ValidateFlagAction(ToolStripItem item, string action)
        {
            var mainForm = PluginBase.MainForm;
            var document = mainForm.CurrentDocument;
            if (document is null) return false;
            if (action.Contains("!IsEditable"))
            {
                if (document.IsEditable) return false;
            }
            else if (action.Contains("IsEditable"))
            {
                if (!document.IsEditable) return false;
            }
            if (action.Contains("!IsSplitted"))
            {
                if (document.IsSplitted) return false;
            }
            else if (action.Contains("IsSplitted"))
            {
                if (!document.IsSplitted) return false;
            }
            if (action.Contains("!IsModified"))
            {
                if (document.IsModified) return false;
            }
            else if (action.Contains("IsModified"))
            {
                if (!document.IsModified) return false;
            }
            if (action.Contains("!IsUntitled"))
            {
                if (document.IsUntitled) return false;
            }
            else if (action.Contains("IsUntitled"))
            {
                if (!document.IsUntitled) return false;
            }
            if (action.Contains("!HasBookmarks"))
            {
                if (document.HasBookmarks) return false;
            }
            else if (action.Contains("HasBookmarks"))
            {
                if (!document.HasBookmarks) return false;
            }
            if (action.Contains("!IsAloneInPane"))
            {
                if (document.IsAloneInPane) return false;
            }
            else if (action.Contains("IsAloneInPane"))
            {
                if (!document.IsAloneInPane) return false;
            }
            if (action.Contains("!HasModified"))
            {
                if (mainForm.HasModifiedDocuments) return false;
            }
            else if (action.Contains("HasModified"))
            {
                if (!mainForm.HasModifiedDocuments) return false;
            }
            if (action.Contains("!HasClosedDocs"))
            {
                if (OldTabsManager.OldTabs.Count > 0) return false;
            }
            else if (action.Contains("HasClosedDocs"))
            {
                if (!(OldTabsManager.OldTabs.Count > 0)) return false;
            }
            if (action.Contains("!ProcessIsRunning"))
            {
                if (mainForm.ProcessIsRunning) return false;
            }
            else if (action.Contains("ProcessIsRunning"))
            {
                if (!mainForm.ProcessIsRunning) return false;
            }
            if (action.Contains("!StandaloneMode"))
            {
                if (mainForm.StandaloneMode) return false;
            }
            else if (action.Contains("StandaloneMode"))
            {
                if (!mainForm.StandaloneMode) return false;
            }
            if (action.Contains("!MultiInstanceMode"))
            {
                if (mainForm.MultiInstanceMode) return false;
            }
            else if (action.Contains("MultiInstanceMode"))
            {
                if (!mainForm.MultiInstanceMode) return false;
            }
            if (action.Contains("!IsFullScreen"))
            {
                if (mainForm.IsFullScreen) return false;
            }
            else if (action.Contains("IsFullScreen"))
            {
                if (!mainForm.IsFullScreen) return false;
            }
            if (action.Contains("!IsOnlyInstance"))
            {
                if (mainForm.GetInstanceCount() == 1) return false;
            }
            else if (action.Contains("IsOnlyInstance"))
            {
                if (mainForm.GetInstanceCount() > 1) return false;
            }
            if (action.Contains("TracksBoolean"))
            {
                bool value = (bool)((SettingObject)PluginBase.Settings).GetValue(((ItemData)item.Tag).Tag);
                if (!value) return false;
            }
            var sci = document.SciControl;
            if (sci != null)
            {
                if (action.Contains("!CanUndo"))
                {
                    if (sci.CanUndo) return false;
                }
                else if (action.Contains("CanUndo"))
                {
                    if (!sci.CanUndo) return false;
                }
                if (action.Contains("!CanRedo"))
                {
                    if (sci.CanRedo) return false;
                }
                else if (action.Contains("CanRedo"))
                {
                    if (!sci.CanRedo) return false;
                }
                if (action.Contains("!CanPaste"))
                {
                    if (sci.CanPaste) return false;
                }
                else if (action.Contains("CanPaste"))
                {
                    if (!sci.CanPaste) return false;
                }
                if (action.Contains("!HasSelection"))
                {
                    if (sci.SelTextSize > 0) return false;
                }
                else if (action.Contains("HasSelection"))
                {
                    if (sci.SelTextSize == 0) return false;
                }
                if (action.Contains("!SaveBOM"))
                {
                    if (sci.SaveBOM) return false;
                }
                else if (action.Contains("SaveBOM"))
                {
                    if (!sci.SaveBOM) return false;
                }
                if (action.Contains("!IsUnicode"))
                {
                    if (ScintillaManager.IsUnicode(sci.Encoding.CodePage)) return false;
                }
                else if (action.Contains("IsUnicode"))
                {
                    if (!ScintillaManager.IsUnicode(sci.Encoding.CodePage)) return false;
                }
                if (action.Contains("SyntaxIs?"))
                {
                    string[] chunks = action.Split('?');
                    if (chunks.Length == 2)
                    {
                        string language = sci.ConfigurationLanguage;
                        if (chunks[chunks.Length - 1] != language.ToUpper()) return false;
                    }
                }
                if (action.Contains("DistroIs?"))
                {
                    var chunks = action.Split('?');
                    if (chunks.Length == 2)
                    {
                        if (chunks[chunks.Length - 1] != DistroConfig.DISTRIBUTION_NAME) return false;
                    }
                }
                if (action.Contains("IsActiveSyntax"))
                {
                    if (((ItemData)item.Tag).Tag != sci.ConfigurationLanguage) return false;
                }
                if (action.Contains("IsActiveEncoding"))
                {
                    int codepage = sci.Encoding.CodePage;
                    if (codepage == Encoding.Default.CodePage) codepage = 0;
                    if (((ItemData)item.Tag).Tag != codepage.ToString()) return false;
                }
                if (action.Contains("IsActiveEOL"))
                {
                    if (((ItemData)item.Tag).Tag != sci.EOLMode.ToString()) return false;
                }
                if (action.Contains("IsDefaultEncoding"))
                {
                    if (sci.Encoding.CodePage != Encoding.Default.CodePage) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Modifies the specified CommandBar item
        /// </summary>
        public static void ExecuteFlagAction(ToolStripItem item, string action, bool value)
        {
            if (action.StartsWithOrdinal("Check:")) ApplyFlagAction(item, FlagActionKind.Check, value);
            else if (action.StartsWithOrdinal("Uncheck:")) ApplyFlagAction(item, FlagActionKind.Uncheck, value);
            else if (action.StartsWithOrdinal("Enable:")) ApplyFlagAction(item, FlagActionKind.Enable, value);
            else if (action.StartsWithOrdinal("Disable:")) ApplyFlagAction(item, FlagActionKind.Disable, value);
            else if (action.StartsWithOrdinal("Visible:")) ApplyFlagAction(item, FlagActionKind.Visible, value);
            else if (action.StartsWithOrdinal("Invisible:")) ApplyFlagAction(item, FlagActionKind.Invisible, value);
        }

        static void ApplyFlagAction(ToolStripItem item, FlagActionKind action, bool value)
        {
            switch (action)
            {
                case FlagActionKind.Check:
                    if (item is ToolStripMenuItem menuItem && menuItem.Checked != value) menuItem.Checked = value;
                    break;
                case FlagActionKind.Uncheck:
                    if (item is ToolStripMenuItem menuItem2)
                    {
                        var checkedValue = !value;
                        if (menuItem2.Checked != checkedValue) menuItem2.Checked = checkedValue;
                    }
                    break;
                case FlagActionKind.Enable:
                    if (item.Enabled != value) item.Enabled = value;
                    break;
                case FlagActionKind.Disable:
                    if (item.Enabled != !value) item.Enabled = !value;
                    break;
                case FlagActionKind.Visible:
                    if (item.Visible != value) item.Visible = value;
                    break;
                case FlagActionKind.Invisible:
                    if (item.Visible != !value) item.Visible = !value;
                    break;
            }
        }

        /// <summary>
        /// Populates the reopen menu from the documents class
        /// </summary>
        public static void PopulateReopenMenu()
        {
            try
            {
                var menu = (ToolStripMenuItem)StripBarManager.FindMenuItem("ReopenMenu");
                menu.DropDownItems.Clear();
                var documents = PluginBase.Settings.PreviousDocuments;
                for (var i = 0; i < documents.Count; i++)
                {
                    var file = documents[i];
                    var item = new ToolStripMenuItem {Tag = file, Text = PathHelper.GetCompactPath(file)};
                    item.Click += Globals.MainForm.Reopen;
                    if (i < ((SettingObject)PluginBase.Settings).MaxRecentFiles) menu.DropDownItems.Add(item);
                    else documents.Remove(file);
                }
                if (PluginBase.Settings.PreviousDocuments.Count > 0)
                {
                    string cleanLabel = TextHelper.GetString("Label.CleanReopenList");
                    string clearLabel = TextHelper.GetString("Label.ClearReopenList");
                    menu.DropDownItems.Add(new ToolStripSeparator());
                    menu.DropDownItems.Add(new ToolStripMenuItem(cleanLabel, null, Globals.MainForm.CleanReopenList));
                    menu.DropDownItems.Add(new ToolStripMenuItem(clearLabel, null, Globals.MainForm.ClearReopenList));
                    menu.Enabled = true;
                }
                else menu.Enabled = false;
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        /// <summary>
        /// Adds a new menu item to the reopen menu
        /// </summary>
        public static void AddNewReopenMenuItem(string file)
        {
            try
            {
                var documents = PluginBase.Settings.PreviousDocuments;
                documents.Remove(file);
                documents.Insert(0, file);
                PopulateReopenMenu();
            }
            catch (Exception ex)
            {
                ErrorManager.ShowError(ex);
            }
        }

        /// <summary>
        /// Gets the active encoding name from the current codepage
        /// </summary>
        public static string GetActiveEncodingName()
        {
            if (PluginBase.MainForm.CurrentDocument is {} document && document.SciControl is {} sci)
            {
                int fileCodePage = -1;
                string fileCharset = string.Empty;
                bool fileContainsBOM = false;
                if (document is Docking.TabbedDocument tabbed)
                {
                    if (tabbed.CachedCodePage == -1 && !document.IsUntitled && !string.IsNullOrEmpty(sci.FileName))
                    {
                        var info = FileHelper.GetEncodingFileInfo(sci.FileName);
                        if (info.CodePage != -1)
                        {
                            tabbed.SetEncodingInfoCache(info.CodePage, info.Charset, info.ContainsBOM);
                        }
                    }
                    fileCodePage = tabbed.CachedCodePage;
                    fileCharset = tabbed.CachedCharset;
                    fileContainsBOM = tabbed.CachedContainsBOM;
                }
                else
                {
                    var info = FileHelper.GetEncodingFileInfo(sci.FileName);
                    fileCodePage = info.CodePage;
                    fileCharset = info.Charset;
                    fileContainsBOM = info.ContainsBOM;
                }
                return FormatEncodingName(sci.Encoding.CodePage, sci.SaveBOM, fileCodePage, fileCharset, fileContainsBOM);
            }
            return TextHelper.GetString("Info.Unknown");
        }

        /// <summary>
        /// Formats the encoding name shown in the status bar from cached metadata.
        /// </summary>
        internal static string FormatEncodingName(int currentCodePage, bool saveBOM, int fileCodePage, string fileCharset, bool fileContainsBOM)
        {
            if (fileCodePage != -1 && currentCodePage == fileCodePage)
            {
                if (IsUnicodeCodePage(fileCodePage))
                {
                    string name = "Unicode (" + fileCharset + ")";
                    return fileContainsBOM ? name + " (BOM)" : name;
                }
                string bitsName = TextHelper.GetStringWithoutMnemonics("Label.8Bits");
                return bitsName + " (" + fileCharset + ")";
            }
            if (currentCodePage == Encoding.UTF8.CodePage)
            {
                return GetLabelAsPlainText("Label.UTF8", true, saveBOM);
            }
            if (currentCodePage == Encoding.UTF7.CodePage)
            {
                return GetLabelAsPlainText("Label.UTF7", true, saveBOM);
            }
            if (currentCodePage == Encoding.BigEndianUnicode.CodePage)
            {
                return GetLabelAsPlainText("Label.BigEndian", true, saveBOM);
            }
            if (currentCodePage == Encoding.Unicode.CodePage)
            {
                return GetLabelAsPlainText("Label.LittleEndian", true, saveBOM);
            }
            return GetLabelAsPlainText("Label.8Bits", false, false);
        }

        static bool IsUnicodeCodePage(int codepage)
            => codepage == Encoding.UTF7.CodePage
               || codepage == Encoding.UTF8.CodePage
               || codepage == Encoding.UTF32.CodePage
               || codepage == Encoding.BigEndianUnicode.CodePage
               || codepage == Encoding.Unicode.CodePage;

        /// <summary>
        /// Gets a label as plain text by removing the accelerator key
        /// </summary>
        public static string GetLabelAsPlainText(string name, bool unicode, bool hasBOM)
        {
            string label = TextHelper.GetStringWithoutMnemonics(name);
            if (unicode) label = "Unicode (" + label.ToLower() + ")";
            return hasBOM ? label + " (BOM)" : label;
        }
    }
}