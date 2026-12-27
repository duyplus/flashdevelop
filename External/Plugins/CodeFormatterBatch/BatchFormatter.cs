using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ASCompletion.Context;
using CodeFormatter;
using CodeFormatter.Handlers;
using CodeFormatter.Utilities;
using PluginCore;
using PluginCore.Helpers;
using PluginCore.Managers;

namespace CodeFormatterBatch
{
    /// <summary>
    /// Batch formats many documents or project files using the CodeFormatter
    /// engines. Formatting (the CPU heavy part) runs on background threads via
    /// Task.Run; Scintilla controls are only touched on the UI thread and file
    /// IO happens off it. Cancellation is cooperative and never crashes the run.
    /// </summary>
    internal class BatchFormatter
    {
        public enum BatchMode
        {
            OpenDocuments,
            CurrentProject,
            CustomFolder
        }

        public enum FileResult
        {
            Formatted,
            Skipped,
            Failed,
            Cancelled
        }

        public class BatchItem
        {
            public string FilePath;
            public bool IsOpenDocument;
            public string Error;
            public FileResult Result;
        }

        const int TYPE_AS3 = 0;
        const int TYPE_MXML = 1;
        const int TYPE_XML = 2;
        const int TYPE_CPP = 3;
        const int TYPE_UNKNOWN = 4;

        readonly CodeFormatter.PluginMain formatterPlugin;
        readonly ISettings appSettings;

        public BatchFormatter(CodeFormatter.PluginMain formatterPlugin, ISettings appSettings)
        {
            this.formatterPlugin = formatterPlugin;
            this.appSettings = appSettings;
        }

        /// <summary>
        /// Collects the files to process. Must be called on the UI thread.
        /// </summary>
        public List<BatchItem> CollectItems(BatchMode mode, string folderPath)
        {
            var items = new List<BatchItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            switch (mode)
            {
                case BatchMode.OpenDocuments:
                    foreach (var doc in PluginBase.MainForm.Documents)
                    {
                        var file = doc?.SciControl?.FileName;
                        if (string.IsNullOrEmpty(file) || doc.IsUntitled || !File.Exists(file)) continue;
                        if (seen.Add(file)) items.Add(new BatchItem {FilePath = file, IsOpenDocument = true});
                    }
                    break;

                case BatchMode.CurrentProject:
                    foreach (var file in GetAllProjectFiles(PluginBase.CurrentProject))
                    {
                        if (seen.Add(file)) items.Add(new BatchItem {FilePath = file});
                    }
                    break;

                case BatchMode.CustomFolder:
                    if (Directory.Exists(folderPath))
                    {
                        var files = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
                            .Where(File.Exists).OrderBy(f => f, StringComparer.OrdinalIgnoreCase);
                        foreach (var file in files)
                        {
                            if (seen.Add(file)) items.Add(new BatchItem {FilePath = file});
                        }
                    }
                    break;
            }
            return items;
        }

        /// <summary>
        /// Runs the batch on a background thread. Progress is reported through
        /// callbacks that the caller must marshal to the UI thread itself.
        /// This method runs asynchronously and returns when the batch completes.
        /// </summary>
        public async Task RunBatchAsync(List<BatchItem> items, bool saveOpenDocuments, Action<int, string> onProgress, CancellationToken token)
        {
            int index = 0;
            foreach (var item in items)
            {
                if (token.IsCancellationRequested)
                {
                    for (int i = index; i < items.Count; i++) items[i].Result = FileResult.Cancelled;
                    break;
                }
                onProgress?.Invoke(index, item.FilePath);
                index++;
                try
                {
                    if (item.IsOpenDocument) await ProcessOpenDocumentAsync(item, saveOpenDocuments, token);
                    else await ProcessFileAsync(item);
                }
                catch (OperationCanceledException)
                {
                    item.Result = FileResult.Cancelled;
                    for (int i = index; i < items.Count; i++) items[i].Result = FileResult.Cancelled;
                    break;
                }
                catch (Exception ex)
                {
                    item.Result = FileResult.Failed;
                    item.Error = ex.Message;
                }
            }
        }

        #region Per-item processing

        /// <summary>
        /// Formats an open document. All Scintilla access is marshaled to the
        /// UI thread; the CPU heavy formatting runs on this background thread.
        /// </summary>
        async Task ProcessOpenDocumentAsync(BatchItem item, bool saveOpenDocuments, CancellationToken token)
        {
            var settings = formatterPlugin.Settings as CodeFormatter.Settings;
            if (settings is null)
            {
                item.Result = FileResult.Failed;
                item.Error = "CodeFormatter settings are unavailable";
                return;
            }

            // Phase 1 (UI thread): locate the document and read its text.
            string source = null;
            int eolMode = 0;
            int type = TYPE_UNKNOWN;
            await SafeUiInvokeAsync(() =>
            {
                var doc = FindOpenDocument(item.FilePath);
                if (doc is null)
                {
                    item.Result = FileResult.Skipped;
                    item.Error = "No longer open";
                    return;
                }
                var sci = doc.SciControl;
                if (sci is null || !doc.IsEditable)
                {
                    item.Result = FileResult.Skipped;
                    item.Error = "Not editable";
                    return;
                }
                if (FileHelper.FileIsReadOnly(sci.FileName))
                {
                    item.Result = FileResult.Skipped;
                    item.Error = "File is read-only";
                    return;
                }
                type = GetDocumentType(sci);
                if (type == TYPE_UNKNOWN)
                {
                    item.Result = FileResult.Skipped;
                    item.Error = "No formatter for this file type";
                    return;
                }
                source = sci.Text;
                eolMode = sci.EOLMode;
            });
            if (source is null) return; // a skip reason was recorded above

            // Phase 2 (background thread): do the CPU heavy formatting.
            string formatted = await FormatSourceAsync(type, item.FilePath, source, settings, token);
            if (formatted is null)
            {
                item.Result = FileResult.Failed;
                item.Error = "Could not format";
                return;
            }

            token.ThrowIfCancellationRequested();

            // Phase 3 (UI thread): apply the result.
            await SafeUiInvokeAsync(() =>
            {
                var current = FindOpenDocument(item.FilePath);
                if (current is null) throw new InvalidOperationException("Document was closed during formatting.");
                var currentSci = current.SciControl;
                if (currentSci is null) throw new InvalidOperationException("Document is not editable.");
                if (currentSci.Text != source) throw new InvalidOperationException("Document was modified during formatting.");
                currentSci.BeginUndoAction();
                try
                {
                    currentSci.Text = formatted;
                    currentSci.ConvertEOLs(eolMode);
                }
                finally
                {
                    currentSci.EndUndoAction();
                }
                if (saveOpenDocuments)
                {
                    var file = currentSci.FileName;
                    if (!string.IsNullOrEmpty(file) && !current.IsUntitled) current.Save(file);
                }
            });
            item.Result = FileResult.Formatted;
        }

        /// <summary>
        /// Formats a closed file; all IO and formatting happen on this
        /// background thread.
        /// </summary>
        async Task ProcessFileAsync(BatchItem item)
        {
            var settings = formatterPlugin.Settings as CodeFormatter.Settings;
            if (settings is null)
            {
                item.Result = FileResult.Failed;
                item.Error = "CodeFormatter settings are unavailable";
                return;
            }
            var info = FileHelper.GetEncodingFileInfo(item.FilePath);
            if (info.CodePage == -1)
            {
                item.Result = FileResult.Skipped;
                item.Error = "File is locked";
                return;
            }
            if (FileHelper.FileIsReadOnly(item.FilePath))
            {
                item.Result = FileResult.Skipped;
                item.Error = "File is read-only";
                return;
            }
            var type = GetFileTypeByPath(item.FilePath);
            if (type == TYPE_UNKNOWN)
            {
                item.Result = FileResult.Skipped;
                item.Error = "No formatter for this file type";
                return;
            }
            string formatted = await FormatSourceAsync(type, item.FilePath, info.Contents, settings, CancellationToken.None);
            if (formatted is null)
            {
                item.Result = FileResult.Failed;
                item.Error = "Could not format";
                return;
            }
            var encoding = Encoding.GetEncoding(info.CodePage);
            FileHelper.WriteFile(item.FilePath, formatted, encoding, info.ContainsBOM);
            item.Result = FileResult.Formatted;
        }

        #endregion

        #region Formatting engines

        /// <summary>
        /// Runs the matching CodeFormatter engine on a background thread.
        /// Returns null when the source could not be formatted.
        /// </summary>
        async Task<string> FormatSourceAsync(int type, string filePath, string source, CodeFormatter.Settings settings, CancellationToken token)
        {
            return await Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();
                string resultData;
                switch (type)
                {
                    case TYPE_AS3:
                        var asPrinter = new ASPrettyPrinter(true, source);
                        FormatUtility.configureASPrinter(asPrinter, settings);
                        resultData = asPrinter.print(0);
                        break;

                    case TYPE_MXML:
                    case TYPE_XML:
                        var mxmlPrinter = new MXMLPrettyPrinter(source);
                        FormatUtility.configureMXMLPrinter(mxmlPrinter, settings);
                        resultData = mxmlPrinter.print(0);
                        break;

                    case TYPE_CPP:
                        var asi = new AStyleInterface();
                        string optionData = GetOptionData(sciLanguage(filePath), settings);
                        resultData = asi.FormatSource(source, optionData);
                        if (!string.IsNullOrEmpty(resultData) && !optionData.Contains("--delete-empty-lines"))
                        {
                            resultData = Regex.Replace(resultData, @"^\s+$[\r\n]*", Environment.NewLine, RegexOptions.Multiline);
                        }
                        return string.IsNullOrEmpty(resultData) ? null : resultData;

                    default:
                        return null;
                }
                return string.IsNullOrEmpty(resultData) ? null : resultData;
            }, token);
        }

        /// <summary>
        /// Mirrors the options logic of the CodeFormatter plugin for astyle.
        /// </summary>
        string GetOptionData(string language, CodeFormatter.Settings settings)
        {
            string optionData = language == "cpp"
                ? settings.Pref_AStyle_CPP
                : settings.Pref_AStyle_Others;
            if (string.IsNullOrEmpty(optionData))
            {
                int tabSize = appSettings.TabWidth;
                bool useTabs = appSettings.UseTabs;
                int spaceSize = appSettings.IndentSize;
                CodingStyle codingStyle = appSettings.CodingStyle;
                optionData = AStyleInterface.DefaultOptions + " --mode=c";
                if (language != "cpp") optionData += "s"; // --mode=cs
                if (useTabs) optionData += " --indent=force-tab=" + tabSize;
                else optionData += " --indent=spaces=" + spaceSize;
                if (codingStyle == CodingStyle.BracesAfterLine) optionData += " --style=allman";
                else optionData += " --style=attach";
            }
            return optionData;
        }

        #endregion

        #region Type detection

        /// <summary>
        /// Determines the formatter type of an open Scintilla control.
        /// Must be called on the UI thread.
        /// </summary>
        int GetDocumentType(ScintillaNet.ScintillaControl sci)
        {
            var ext = Path.GetExtension(sci.FileName).ToLower();
            var lang = sci.ConfigurationLanguage.ToLower();
            if (ASContext.Context.CurrentModel.Context is { } ctx && ctx.GetType().ToString().Equals("AS3Context.Context"))
            {
                if (ext == ".as") return TYPE_AS3;
                if (ext == ".mxml") return TYPE_MXML;
            }
            else if (lang == "xml") return TYPE_XML;
            else if (sci.Lexer == 3 && Win32.ShouldUseWin32()) return TYPE_CPP;
            return TYPE_UNKNOWN;
        }

        /// <summary>
        /// Determines the formatter type of a file path for closed files.
        /// </summary>
        int GetFileTypeByPath(string filePath)
        {
            var ext = Path.GetExtension(filePath).ToLower();
            switch (ext)
            {
                case ".as":
                    return TYPE_AS3;
                case ".mxml":
                    return TYPE_MXML;
                case ".xml":
                case ".xhtml":
                    return TYPE_XML;
                case ".cpp":
                case ".c":
                case ".h":
                case ".hpp":
                    return Win32.ShouldUseWin32() ? TYPE_CPP : TYPE_UNKNOWN;
                default:
                    return TYPE_UNKNOWN;
            }
        }

        string sciLanguage(string filePath)
        {
            var ext = Path.GetExtension(filePath).ToLower();
            return ext == ".cpp" || ext == ".c" || ext == ".hpp" ? "cpp" : "cs";
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Finds an open document by its file path. Must be called on the UI thread.
        /// </summary>
        ITabbedDocument FindOpenDocument(string filePath)
        {
            foreach (var doc in PluginBase.MainForm.Documents)
            {
                if (doc?.SciControl?.FileName == filePath) return doc;
            }
            return null;
        }

        /// <summary>
        /// Enumerates all source files of a project (same logic as CodeRefactor).
        /// </summary>
        static IEnumerable<string> GetAllProjectFiles(IProject project)
        {
            if (project is null) return Array.Empty<string>();
            var files = new List<string>();
            var filters = project.DefaultSearchFilter.Split(';');
            foreach (var path in project.SourcePaths)
            {
                foreach (var filter in filters)
                {
                    files.AddRange(Directory.GetFiles(project.GetAbsolutePath(path), filter, SearchOption.AllDirectories));
                }
            }
            return files.FindAll(File.Exists);
        }

        /// <summary>
        /// Marshals an action to the UI thread and awaits its completion,
        /// rethrowing UI-thread exceptions. If the main form is gone or being
        /// disposed, fails fast with a catchable exception. The continuation
        /// runs on a thread-pool thread, so the calling background thread is
        /// never blocked — this is what removes the former UI-thread freeze.
        /// </summary>
        async Task SafeUiInvokeAsync(Action action)
        {
            var form = PluginBase.MainForm as Form;
            if (form is null || form.IsDisposed || !form.IsHandleCreated) 
                throw new InvalidOperationException("Main form is closing.");
            
            if (form.InvokeRequired)
            {
                var tcs = new TaskCompletionSource<bool>();
                try 
                { 
                    form.BeginInvoke(new Action(() => 
                    {
                        try 
                        { 
                            action(); 
                            tcs.SetResult(true); 
                        }
                        catch (Exception ex) 
                        { 
                            tcs.SetException(ex); 
                        }
                    }));
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Main form is closing.", ex);
                }
                await tcs.Task;
            }
            else action();
        }

        #endregion
    }
}
