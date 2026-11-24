using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace SyncMind
{
    public partial class App : System.Windows.Application
    {
        // Single instance: one SyncMind per Windows session, however it is launched (MSIX, Start menu, SyncMind.exe, dotnet run).
        private const string MutexName = @"Local\SyncMind_SingleInstance_Mutex";
        private const string ActivateEventName = @"Local\SyncMind_Activate_Event";
        private Mutex? _instanceMutex;
        private EventWaitHandle? _activateEvent;

        protected override void OnStartup(StartupEventArgs e)
        {
            if (!AcquireSingleInstance())
            {
                // Already running: wake the first copy, then quit before any window or tray icon exists.
                try { EventWaitHandle.OpenExisting(ActivateEventName).Set(); } catch { }
                Shutdown(0);
                return;
            }
            DispatcherUnhandledException += OnUiException;
            AppDomain.CurrentDomain.UnhandledException += (_, a) => LogCrash(a.ExceptionObject as Exception);
            ThemeManager.ApplySaved();
            base.OnStartup(e);
            WindowTheme.Register();
            CheckWebView2Runtime();
        }

        private bool AcquireSingleInstance()
        {
            try
            {
                _instanceMutex = new Mutex(true, MutexName, out bool createdNew);
                if (!createdNew) return false;
                _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
                var listener = new Thread(() =>
                {
                    while (_activateEvent.WaitOne())
                        Dispatcher.BeginInvoke(new Action(() => (MainWindow as SyncMind.MainWindow)?.BringToFront()));
                }) { IsBackground = true, Name = "SyncMind-Activate" };
                listener.Start();
                return true;
            }
            catch (Exception ex)
            {
                LogCrash(ex);
                return true; // if the guard itself fails, still let the app start
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { _instanceMutex?.ReleaseMutex(); } catch { }
            _instanceMutex?.Dispose();
            base.OnExit(e);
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
