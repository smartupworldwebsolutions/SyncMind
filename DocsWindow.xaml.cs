using System.Windows;

namespace OmniAIHub
{
    public partial class DocsWindow : Window
    {
        public DocsWindow() => InitializeComponent();
        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
