using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace SyncMind
{
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += OnUiException;
            AppDomain.CurrentDomain.UnhandledException += (_, a) => LogCrash(a.ExceptionObject as Exception);
            ThemeManager.ApplySaved();
            base.OnStartup(e);
            WindowTheme.Register();
            CheckWebView2Runtime();
        }

        private static void CheckWebView2Runtime()
        {
            try
            {
                string? version = CoreWebView2Environment.GetAvailableBrowserVersionString();
                if (!string.IsNullOrEmpty(version)) return;
            }
            catch (Exception ex) { LogCrash(ex); }

            var answer = System.Windows.MessageBox.Show(
                "SyncMind needs the free Microsoft WebView2 Runtime to show AI websites, but it was not found on this PC.\n\nOpen the Microsoft download page now?",
                "SyncMind - WebView2 Runtime missing",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Yes)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "https://developer.microsoft.com/microsoft-edge/webview2/#download",
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }

        private void OnUiException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogCrash(e.Exception);
            e.Handled = true;
            System.Windows.MessageBox.Show(
                "Something went wrong, but SyncMind kept running.\n\n" + e.Exception.Message +
                "\n\nDetails were saved to crash.log in the app data folder (the ☰ menu > About SyncMind > Your data > Open).",
                "SyncMind", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private static void LogCrash(Exception? ex)
        {
            try
            {
                Directory.CreateDirectory(SyncMind.MainWindow.AppDataDir);
                File.AppendAllText(Path.Combine(SyncMind.MainWindow.AppDataDir, "crash.log"),
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}\r\n\r\n");
            }
            catch { }
        }
    }
}
