using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;

namespace OmniAIHub
{
    public sealed class TrayIconManager : IDisposable
    {
        private readonly Window _window;
        private readonly NotifyIcon _notifyIcon;
        private bool _allowExit;

        public TrayIconManager(Window window, string assetsDir)
        {
            _window = window;

            Icon appIcon = LoadOrCreateIcon(assetsDir);

            var menu = new ContextMenuStrip();
            var openItem = new ToolStripMenuItem("Show OmniAI Hub", null, (_, _) => RestoreWindow());
            var exitItem = new ToolStripMenuItem("Exit", null, (_, _) => ExitApp());
            menu.Items.Add(openItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _notifyIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "OmniAI Hub - Multi-AI Sync Workspace",
                ContextMenuStrip = menu,
                Visible = true
            };
            _notifyIcon.DoubleClick += (_, _) => RestoreWindow();
// StateChanged handled by MainWindow via Settings
            _window.Closing += Window_Closing;
        }

        private static Icon LoadOrCreateIcon(string assetsDir)
        {
            string pngPath = Path.Combine(assetsDir, "StoreLogo.png");
            if (File.Exists(pngPath))
            {
                using var bmp = new Bitmap(pngPath);
                using var resized = new Bitmap(bmp, new System.Drawing.Size(32, 32));
                IntPtr hIcon = resized.GetHicon();
                return (Icon)Icon.FromHandle(hIcon).Clone();
            }

            using var fallback = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(fallback))
            {
                g.Clear(Color.FromArgb(24, 28, 38));
                using var brush = new SolidBrush(Color.FromArgb(72, 168, 255));
                g.FillEllipse(brush, 5, 5, 22, 22);
            }
            IntPtr hFallback = fallback.GetHicon();
            return (Icon)Icon.FromHandle(hFallback).Clone();
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (_window.WindowState == WindowState.Minimized)
            {
                _window.Hide();
                _notifyIcon.ShowBalloonTip(
                    1500,
                    "OmniAI Hub",
                    "Minimized to system tray. Double-click the tray icon to restore.",
                    ToolTipIcon.Info);
            }
        }

        private void Window_Closing(object? sender, CancelEventArgs e)
        {
            if (!_allowExit)
            {
                e.Cancel = true;
                _window.WindowState = WindowState.Minimized;
                _window.Hide();
            }
        }

        public void RestoreWindow()
        {
            _window.Show();
            _window.WindowState = WindowState.Normal;
            _window.Activate();
        }

        public void ExitApp()
        {
            _allowExit = true;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }
}
