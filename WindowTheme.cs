using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace OmniAIHub
{
    /// <summary>Colours the Windows title bar to match the app theme, and gives an unpackaged run its own taskbar identity.</summary>
    internal static class WindowTheme
    {
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern int GetCurrentPackageFullName(ref int length, StringBuilder? name);

        private static int Bgr(byte r, byte g, byte b) => r | (g << 8) | (b << 16);

        private static readonly System.Collections.Generic.HashSet<Window> _scaled = new();

        public static void Register()
        {
            try
            {
                // Packaged (Store/MSIX) apps already have an identity; an unpackaged run gets one so Windows shows the right taskbar icon.
                int len = 0;
                if (GetCurrentPackageFullName(ref len, null) == 15700 /* APPMODEL_ERROR_NO_PACKAGE */)
                    SetCurrentProcessExplicitAppUserModelID("Smartupworld.OmniAIHub");
            }
            catch { }
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
                new RoutedEventHandler((s, _) => { if (s is Window w) { Apply(w); if (_scaled.Add(w)) ThemeManager.ScaleWindow(w); } }));
        }

        public static void Apply(Window w)
        {
            try
            {
                IntPtr h = new WindowInteropHelper(w).Handle;
                if (h == IntPtr.Zero) return;
                int on = 1;
                DwmSetWindowAttribute(h, 20, ref on, sizeof(int));   // dark title bar (Windows 10 20H1+ / 11)
                int caption = Bgr(0x0F, 0x11, 0x17);                 // same as the app background
                int text = Bgr(0xE5, 0xE7, 0xEB);
                int border = Bgr(0x26, 0x2B, 0x3D);
                DwmSetWindowAttribute(h, 35, ref caption, sizeof(int)); // title bar colour (Windows 11 only; ignored on 10)
                DwmSetWindowAttribute(h, 36, ref text, sizeof(int));
                DwmSetWindowAttribute(h, 34, ref border, sizeof(int));
            }
            catch { }
        }
    }
}
