using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using PluginCore;
using PluginCore.Helpers;
using PluginCore.Managers;
using PluginCore.Utilities;

namespace FlashDevelop
{
    static class Program
    {
        [STAThread]
        static void Main(string[] arguments)
        {
            FlashDevelop.Helpers.StartupProfiler.Mark("Program.Main");
            InitializeProfileOptimization();
            if (Win32.ShouldUseWin32())
            {
                if (SingleInstanceApp.AlreadyExists)
                {
                    if (!MultiInstanceMode || arguments.Contains("-reuse")) SingleInstanceApp.NotifyExistingInstance(arguments);
                    else RunFlashDevelopWithErrorHandling(arguments, false);
                }
                else RunFlashDevelopWithErrorHandling(arguments, true);
            }
            else // For other platforms
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                MainForm.IsFirst = true;
                MainForm.Arguments = arguments;
                Application.Run(new MainForm());
            }
        }

        /// <summary>
        /// Run FlashDevelop and catch any unhandled exceptions.
        /// </summary>
        static void RunFlashDevelopWithErrorHandling(string[] arguments, bool isFirst)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            InitializeThreadExceptionHandling();
            MainForm.IsFirst = isFirst;
            MainForm.Arguments = arguments;
            var mainForm = new MainForm();
            SingleInstanceApp.NewInstanceMessage += (_, message) =>
            {
                MainForm.Arguments = message as string[];
                mainForm.ProcessParameters(message as string[]);
            };
            try
            {
                SingleInstanceApp.Initialize();
                Application.Run(mainForm);
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an unexpected problem while running FlashDevelop: " + ex.Message, "Error");
            }
            finally
            {
                SingleInstanceApp.Close();
            }
        }

        /// <summary>
        /// Checks if we should run in multi instance mode.
        /// </summary>
        public static bool MultiInstanceMode => File.Exists(Path.Combine(PathHelper.AppDir, ".multi"));

        /// <summary>
        /// Enables Multicore JIT so method compilation is spread across cores on warm starts.
        /// </summary>
        static void InitializeProfileOptimization()
        {
            // PathHelper.DataDir depends on PluginBase.MainForm which is not created yet.
            var appDataDir = Path.Combine(PathHelper.AppDir, "Data");
            if (!TryStartProfileOptimization(appDataDir))
            {
                TryStartProfileOptimization(Path.Combine(PathHelper.UserAppDir, "Data"));
            }
        }

        static bool TryStartProfileOptimization(string dataDir)
        {
            try
            {
                if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
                if (!Directory.Exists(dataDir)) return false;
                System.Runtime.ProfileOptimization.SetProfileRoot(dataDir);
                System.Runtime.ProfileOptimization.StartProfile("FlashDevelop.profile");
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Register a UI-thread exception handler so errors are logged and
        /// shown to the user instead of killing the app silently.
        /// </summary>
        static void InitializeThreadExceptionHandling()
        {
            // Default mode already routes UI-thread errors to ThreadException;
            // set it explicitly so behavior is not implicit.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
        }

        /// <summary>
        /// Handle exceptions on the UI thread: log them and show a user-friendly message.
        /// </summary>
        static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            var ex = e.Exception;
            ErrorManager.AddToLog($"UI Thread Exception [{ex.GetType().Name}] at {ex.TargetSite}: {ex.Message}", ex);
            var detail = ex.Message;
#if DEBUG
            detail += $"\n\n{ex.StackTrace}";
#endif
            MessageBox.Show(detail, "FlashDevelop Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}