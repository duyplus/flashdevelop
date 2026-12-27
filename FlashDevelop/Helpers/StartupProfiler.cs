using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using PluginCore.Helpers;

namespace FlashDevelop.Helpers
{
    /// <summary>
    /// Opt-in startup profiler. No-op unless FD_PROFILE_STARTUP=1.
    /// Writes elapsed marks to Data/startup-profile.log.
    /// </summary>
    internal static class StartupProfiler
    {
        public static readonly bool Enabled = Environment.GetEnvironmentVariable("FD_PROFILE_STARTUP") == "1";
        static readonly Stopwatch Watch = Enabled ? Stopwatch.StartNew() : null;
        static readonly List<(string Label, long ElapsedMs)> Marks = Enabled ? new List<(string, long)>() : null;
        static readonly object SyncRoot = new object();

        public static void Mark(string label)
        {
            if (!Enabled) return;
            lock (SyncRoot) Marks.Add((label, Watch.ElapsedMilliseconds));
        }

        public static IDisposable Measure(string label)
        {
            if (!Enabled) return null;
            return new Scope(label);
        }

        sealed class Scope : IDisposable
        {
            readonly string label;
            readonly long start = Watch.ElapsedMilliseconds;

            public Scope(string label) => this.label = label;

            public void Dispose() => Mark($"{label} [{Watch.ElapsedMilliseconds - start} ms]");
        }

        public static void DumpToFile(string path = null)
        {
            if (!Enabled) return;
            try
            {
                if (path is null)
                {
                    var dir = PathHelper.DataDir;
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    path = Path.Combine(dir, "startup-profile.log");
                }
                var sb = new StringBuilder();
                long previous = 0;
                lock (SyncRoot)
                {
                    sb.AppendLine($"# FlashDevelop startup profile {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    foreach (var mark in Marks)
                    {
                        sb.AppendLine($"{mark.ElapsedMs,8} ms (+{mark.ElapsedMs - previous,5} ms) {mark.Label}");
                        previous = mark.ElapsedMs;
                    }
                }
                File.WriteAllText(path, sb.ToString());
            }
            catch { /* profiling must never break startup */ }
        }
    }
}
