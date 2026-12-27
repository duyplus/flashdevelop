using System;
using System.Windows.Forms;
using PluginCore;
using PluginCore.Managers;

namespace CodeFormatterBatch
{
    /// <summary>
    /// Formats many open documents or all files of the current project at once.
    /// Formatting runs on background threads; the UI thread is only touched
    /// for document collection, Scintilla updates and saving.
    /// </summary>
    public class PluginMain : IPlugin
    {
        const string CodeFormatterGuid = "f7f1e15b-282a-4e55-ba58-5f2c02765247";

        ToolStripMenuItem batchMenuItem;
        BatchFormatForm batchForm;
        readonly object syncRoot = new object();

        #region Required Properties

        /// <summary>
        /// Api level of the plugin
        /// </summary>
        public int Api => 1;

        /// <summary>
        /// Name of the plugin
        /// </summary>
        public string Name { get; } = nameof(CodeFormatterBatch);

        /// <summary>
        /// GUID of the plugin
        /// </summary>
        public string Guid { get; } = "3c1f2a86-9b4e-4d2f-a6c1-5e0d8b7f4a92";

        /// <summary>
        /// Author of the plugin
        /// </summary>
        public string Author { get; } = "FlashDevelop Team";

        /// <summary>
        /// Description of the plugin
        /// </summary>
        public string Description { get; } = "Formats multiple documents or project files at once in the background.";

        /// <summary>
        /// Web address for help
        /// </summary>
        public string Help { get; } = "https://www.flashdevelop.org/community/";

        /// <summary>
        /// Object that contains the settings
        /// </summary>
        public object Settings => null;

        #endregion

        #region Required Methods

        /// <summary>
        /// Initializes the plugin
        /// </summary>
        public void Initialize()
        {
            EventManager.AddEventHandler(this, EventType.Command);
            try
            {
                CreateMenuItem();
            }
            catch (Exception ex)
            {
                ErrorManager.AddToLog("CodeFormatterBatch: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Disposes the plugin
        /// </summary>
        public void Dispose()
        {
            EventManager.RemoveEventHandler(this);
            lock (syncRoot)
            {
                batchForm?.Dispose();
                batchForm = null;
            }
        }

        /// <summary>
        /// Handles the incoming events
        /// </summary>
        public void HandleEvent(object sender, NotifyEvent e, HandlingPriority priority)
        {
            if (e.Type != EventType.Command) return;
            var de = (DataEvent)e;
            // The CodeRefactor plugin offers its menu to other plugins; when it
            // does, move our item from the top level into the Refactor menu.
            if (de.Action == "CodeRefactor.Menu" && de.Data is ToolStripDropDownItem menu)
            {
                AttachToMenu(menu);
            }
        }

        #endregion

        #region Custom Methods

        /// <summary>
        /// Creates the menu item. It stays a top-level item until the
        /// CodeRefactor plugin offers its menu through the CodeRefactor.Menu
        /// event, at which point it is moved into the Refactor menu.
        /// </summary>
        void CreateMenuItem()
        {
            batchMenuItem = new ToolStripMenuItem("Format documents in batch...");
            batchMenuItem.Click += OnBatchFormatClicked;
            PluginBase.MainForm.MenuStrip.Items.Add(batchMenuItem);
        }

        /// <summary>
        /// Moves the menu item into the Refactor menu, once
        /// </summary>
        void AttachToMenu(ToolStripDropDownItem menu)
        {
            if (batchMenuItem is null || menu.DropDownItems.Contains(batchMenuItem)) return;
            if (batchMenuItem.Owner is ToolStrip owner) owner.Items.Remove(batchMenuItem);
            menu.DropDownItems.Add(batchMenuItem);
        }

        /// <summary>
        /// Opens the batch format dialog, at most one instance at a time
        /// </summary>
        void OnBatchFormatClicked(object sender, EventArgs e)
        {
            lock (syncRoot)
            {
                if (batchForm is {IsDisposed: false})
                {
                    batchForm.Activate();
                    return;
                }
                var formatterPlugin = FindFormatterPlugin();
                if (formatterPlugin is null)
                {
                    TraceManager.Add("CodeFormatterBatch: the CodeFormatter plugin is required but not loaded.", -3);
                    PluginBase.MainForm.CallCommand("PluginCommand", "ResultsPanel.ShowResults");
                    return;
                }
                batchForm = new BatchFormatForm(formatterPlugin);
                batchForm.Show(PluginBase.MainForm);
            }
        }

        /// <summary>
        /// Gets the loaded CodeFormatter plugin instance, if any
        /// </summary>
        internal static CodeFormatter.PluginMain FindFormatterPlugin()
        {
            try
            {
                if (PluginBase.MainForm.FindPlugin(CodeFormatterGuid) is CodeFormatter.PluginMain plugin)
                {
                    return plugin;
                }
            }
            catch (Exception)
            {
                // The plugin is not registered/loaded.
            }
            return null;
        }

        #endregion
    }
}
