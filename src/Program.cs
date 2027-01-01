using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;

[assembly: AssemblyTitle("NV-Unlock View")]
[assembly: AssemblyDescription("Before/After GPU Viewer, AI/CUDA Optimizer & USB Updater for nv-uefi-unlocker")]
[assembly: AssemblyProduct("NV-Unlock View")]

namespace NvUnlockView
{
    public static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        public static int Main(string[] args)
        {
            // Optional elevated registry tweak worker (invoked via UAC only when user clicks a prerequisite button)
            if (args != null && args.Length >= 3 && string.Equals(args[0], "--apply-tweak", StringComparison.OrdinalIgnoreCase))
            {
                var r = WindowsTweaks.ExecuteTweakAction(args[1]);
                try
                {
                    System.IO.File.WriteAllText(args[2], (r.Success ? "OK\n" : "ERR\n") + (r.Message ?? ""), System.Text.Encoding.UTF8);
                }
                catch
                {
                    return 1;
                }
                return r.Success ? 0 : 1;
            }

            // Optional headless probe for CI / verification (writes nothing to disk)
            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-check", StringComparison.OrdinalIgnoreCase))
            {
                AttachConsole(-1);
                string dir = args.Length > 1 ? args[1] : AppDomain.CurrentDomain.BaseDirectory;
                var live = HardwareProbe.ProbeAllGpus();
                string logPath = LogParsers.FindLoaderLog(dir);
                var ldr = !string.IsNullOrEmpty(logPath) ? LogParsers.ParseLoaderLogFile(logPath) : null;
                var merged = LogParsers.Merge(live, ldr, null);
                Console.WriteLine("APP=NV-Unlock View " + AppMeta.DisplayVersion);
                Console.WriteLine("LOADER=" + (ldr != null ? ldr.LoaderVersion + " (" + ldr.FilePath + ")" : "NONE"));
                Console.WriteLine("GPUS=" + merged.Count);
                foreach (var g in merged)
                {
                    Console.WriteLine(string.Format("  GPU{0}: {1} | BDF={2} | Arch={3} | Verdict={4} | SM={5}->{6} | CUDA={7}->{8} | BAR1={9}MiB",
                        g.DisplayIndex, g.Name, g.Bdf, g.ArchLabel, g.Verdict,
                        g.BeforeSms, g.LiveSms, g.BeforeCudaCores, g.LiveCudaCores,
                        g.Live != null ? g.Live.Bar1TotalMiB : 0));
                }
                return 0;
            }

            var app = new Application();
            app.DispatcherUnhandledException += (s, e) =>
            {
                try
                {
                    string msg = e.Exception != null ? e.Exception.Message : "Unexpected error";
                    var win = app.MainWindow;
                    ThemedDialog.ShowInfo(win, ThemePalette.Dark, null, "NV-Unlock View", msg, isWarning: true);
                }
                catch
                {
                    MessageBox.Show(e.Exception != null ? e.Exception.ToString() : "Unexpected error",
                        "NV-Unlock View", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                e.Handled = true;
            };
            app.Run(new MainWindow());
            return 0;
        }
    }
}
