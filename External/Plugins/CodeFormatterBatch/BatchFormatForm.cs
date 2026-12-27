using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PluginCore;
using PluginCore.Managers;

namespace CodeFormatterBatch
{
    /// <summary>
    /// Dialog that lets the user batch-format many documents or project files
    /// with progress reporting and a cancel option. Formatting runs on
    /// background threads; the UI thread is never blocked.
    /// </summary>
    public class BatchFormatForm : Form
    {
        enum FormatScope
        {
            OpenDocuments,
            CurrentProject,
            CustomFolder
        }

        readonly CodeFormatter.PluginMain formatterPlugin;
        readonly BatchFormatter batchFormatter;

        RadioButton openDocumentsRadio;
        RadioButton currentProjectRadio;
        RadioButton customFolderRadio;
        TextBox folderTextBox;
        Button folderBrowseButton;
        CheckBox saveDocumentsCheckBox;
        ProgressBar progressBar;
        Label progressLabel;
        Label summaryLabel;
        Button startButton;
        Button cancelButton;
        Button closeButton;
        ListBox resultsListBox;

        CancellationTokenSource cancellationSource;
        Task batchTask;
        bool cancelRequested;

        public BatchFormatForm(CodeFormatter.PluginMain formatterPlugin)
        {
            this.formatterPlugin = formatterPlugin;
            batchFormatter = new BatchFormatter(formatterPlugin, PluginBase.Settings);
            InitializeComponents();
        }

        void InitializeComponents()
        {
            Text = "Batch Format";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new System.Drawing.Size(560, 420);

            var scopeGroup = new GroupBox {Text = "What to format", Location = new System.Drawing.Point(12, 8), Size = new System.Drawing.Size(536, 96)};

            openDocumentsRadio = new RadioButton {Text = "All open documents", Location = new System.Drawing.Point(12, 20), AutoSize = true, Checked = true};
            currentProjectRadio = new RadioButton {Text = "All source files in the current project", Location = new System.Drawing.Point(12, 42), AutoSize = true};
            customFolderRadio = new RadioButton {Text = "All files in a folder", Location = new System.Drawing.Point(12, 64), AutoSize = true};
            folderTextBox = new TextBox {Location = new System.Drawing.Point(180, 64), Width = 280, Enabled = false};
            folderBrowseButton = new Button {Text = "...", Location = new System.Drawing.Point(468, 62), Width = 30, Enabled = false};
            folderBrowseButton.Click += OnFolderBrowseClicked;
            customFolderRadio.CheckedChanged += (s, e) =>
            {
                folderTextBox.Enabled = customFolderRadio.Checked;
                folderBrowseButton.Enabled = customFolderRadio.Checked;
            };

            scopeGroup.Controls.Add(openDocumentsRadio);
            scopeGroup.Controls.Add(currentProjectRadio);
            scopeGroup.Controls.Add(customFolderRadio);
            scopeGroup.Controls.Add(folderTextBox);
            scopeGroup.Controls.Add(folderBrowseButton);

            saveDocumentsCheckBox = new CheckBox
            {
                Text = "Save open documents after formatting",
                Location = new System.Drawing.Point(12, 112),
                AutoSize = true,
                Checked = true
            };

            startButton = new Button {Text = "Start", Location = new System.Drawing.Point(12, 136), Width = 90};
            startButton.Click += OnStartClicked;
            cancelButton = new Button {Text = "Cancel", Location = new System.Drawing.Point(108, 136), Width = 90, Enabled = false};
            cancelButton.Click += OnCancelClicked;
            closeButton = new Button {Text = "Close", Location = new System.Drawing.Point(468, 136), Width = 80, DialogResult = DialogResult.Cancel};
            closeButton.CausesValidation = false;

            progressBar = new ProgressBar {Location = new System.Drawing.Point(12, 168), Size = new System.Drawing.Size(450, 18), Style = ProgressBarStyle.Continuous};
            progressLabel = new Label {Location = new System.Drawing.Point(12, 190), Size = new System.Drawing.Size(536, 20), AutoSize = false, Text = "Ready."};

            resultsListBox = new ListBox {Location = new System.Drawing.Point(12, 214), Size = new System.Drawing.Size(536, 160), IntegralHeight = false};
            summaryLabel = new Label {Location = new System.Drawing.Point(12, 378), Size = new System.Drawing.Size(536, 20), AutoSize = false, Text = string.Empty};

            Controls.Add(scopeGroup);
            Controls.Add(saveDocumentsCheckBox);
            Controls.Add(startButton);
            Controls.Add(cancelButton);
            Controls.Add(closeButton);
            Controls.Add(progressBar);
            Controls.Add(progressLabel);
            Controls.Add(resultsListBox);
            Controls.Add(summaryLabel);

            AcceptButton = startButton;
            CancelButton = cancelButton;
        }

        void OnFolderBrowseClicked(object sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog();
            if (Directory.Exists(folderTextBox.Text)) dialog.SelectedPath = folderTextBox.Text;
            if (dialog.ShowDialog(this) == DialogResult.OK) folderTextBox.Text = dialog.SelectedPath;
        }

        void OnStartClicked(object sender, EventArgs e)
        {
            if (batchTask != null && !batchTask.IsCompleted) return;

            var scope = openDocumentsRadio.Checked ? FormatScope.OpenDocuments
                : currentProjectRadio.Checked ? FormatScope.CurrentProject
                : FormatScope.CustomFolder;
            if (scope == FormatScope.CustomFolder && !Directory.Exists(folderTextBox.Text))
            {
                MessageBox.Show(this, "Please select an existing folder.", "Batch Format",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Collect items on the UI thread (Scintilla and DockPanel are not thread safe).
            var mode = scope == FormatScope.OpenDocuments ? BatchFormatter.BatchMode.OpenDocuments
                : scope == FormatScope.CurrentProject ? BatchFormatter.BatchMode.CurrentProject
                : BatchFormatter.BatchMode.CustomFolder;
            List<BatchFormatter.BatchItem> items;
            try
            {
                items = batchFormatter.CollectItems(mode, folderTextBox.Text);
            }
            catch (Exception ex)
            {
                ErrorManager.AddToLog("Batch format: could not collect files. " + ex.Message, ex);
                return;
            }

            if (items.Count == 0)
            {
                MessageBox.Show(this, "No files to format were found.", "Batch Format",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool saveOpen = saveDocumentsCheckBox.Checked;
            cancellationSource = new CancellationTokenSource();
            cancelRequested = false;
            SetRunningState(true);
            resultsListBox.Items.Clear();
            summaryLabel.Text = string.Empty;
            progressBar.Maximum = items.Count;
            progressBar.Value = 0;

            var token = cancellationSource.Token;
            batchTask = Task.Run(async () =>
            {
                // await is required: RunBatchAsync is async, and without it
                // OnBatchCompleted would fire immediately (and the task would
                // complete while the batch is still running).
                await batchFormatter.RunBatchAsync(items, saveOpen,
                    (index, path) => SafeBeginInvoke(() => UpdateProgress(index, path)),
                    token);
                SafeBeginInvoke(() => OnBatchCompleted(items));
            });
        }

        void OnCancelClicked(object sender, EventArgs e)
        {
            if (cancellationSource is {IsCancellationRequested: false})
            {
                cancelRequested = true;
                cancellationSource.Cancel();
                cancelButton.Enabled = false;
                progressLabel.Text = "Cancelling...";
            }
        }

        /// <summary>
        /// Marshals an update to the UI thread, ignoring updates after disposal.
        /// </summary>
        void SafeBeginInvoke(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(action); }
            catch (Exception) { /* the form is closing; nothing to update */ }
        }

        void UpdateProgress(int index, string path)
        {
            progressBar.Value = Math.Min(index + 1, progressBar.Maximum);
            progressLabel.Text = $"Formatting {index + 1}/{progressBar.Maximum}: {Path.GetFileName(path)}";
        }

        void OnBatchCompleted(List<BatchFormatter.BatchItem> items)
        {
            var counts = new Dictionary<BatchFormatter.FileResult, int>();
            foreach (var item in items)
            {
                counts.TryGetValue(item.Result, out int count);
                counts[item.Result] = count + 1;
                var line = $"{item.Result} - {item.FilePath}";
                if (!string.IsNullOrEmpty(item.Error)) line += $" ({item.Error})";
                resultsListBox.Items.Add(line);
            }

            counts.TryGetValue(BatchFormatter.FileResult.Formatted, out int formattedCount);
            var summary = new StringBuilder();
            summary.Append($"{formattedCount} formatted");
            if (counts.TryGetValue(BatchFormatter.FileResult.Skipped, out int skipped)) summary.Append($", {skipped} skipped");
            if (counts.TryGetValue(BatchFormatter.FileResult.Failed, out int failed)) summary.Append($", {failed} failed");
            if (counts.TryGetValue(BatchFormatter.FileResult.Cancelled, out int cancelled)) summary.Append($", {cancelled} cancelled");
            summaryLabel.Text = summary.ToString();

            progressBar.Value = progressBar.Maximum;
            progressLabel.Text = cancelRequested ? "Cancelled." : "Done.";
            SetRunningState(false);
        }

        void SetRunningState(bool running)
        {
            startButton.Enabled = !running;
            cancelButton.Enabled = running;
            closeButton.Enabled = true;
            openDocumentsRadio.Enabled = !running;
            currentProjectRadio.Enabled = !running;
            customFolderRadio.Enabled = !running;
            folderTextBox.Enabled = !running && customFolderRadio.Checked;
            folderBrowseButton.Enabled = !running && customFolderRadio.Checked;
            saveDocumentsCheckBox.Enabled = !running;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (batchTask != null && !batchTask.IsCompleted)
            {
                var result = MessageBox.Show(this,
                    "A batch format is still running. Cancel it and close anyway?",
                    "Batch Format", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.No)
                {
                    e.Cancel = true;
                    return;
                }
                cancelRequested = true;
                cancellationSource?.Cancel();
                
                // Allow a short grace period for the batch to observe the cancellation
                // and finish gracefully. If it doesn't complete within the timeout,
                // we log a warning and allow the form to close. The batch task will
                // continue in the background but SafeBeginInvoke/SafeUiInvoke will
                // handle disposal gracefully.
                if (!batchTask.Wait(TimeSpan.FromSeconds(2)))
                {
                    TraceManager.Add("Batch format: closing while a batch run is still finishing in the background; remaining files may still be formatted.", -3);
                }
            }
            base.OnFormClosing(e);
        }
    }
}
