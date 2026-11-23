using System;
using System.Windows;
using System.Windows.Threading;

namespace OmniAIHub
{
    public partial class DocsWindow : Window
    {
        public DocsWindow() => InitializeComponent();
        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void CopyDirective_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                System.Windows.Clipboard.SetText(DirectiveBox.Text);
                CopyDirectiveButton.Content = "✓ Copied!";
            }
            catch
            {
                // another program was holding the clipboard; select the text so Ctrl+C works instead
                DirectiveBox.Focus();
                DirectiveBox.SelectAll();
                CopyDirectiveButton.Content = "Select + Ctrl+C";
            }
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (_, _) => { timer.Stop(); CopyDirectiveButton.Content = "📋 Copy Directive"; };
            timer.Start();
        }
    }
}
