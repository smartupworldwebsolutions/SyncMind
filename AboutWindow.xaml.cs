using System.Windows;

namespace OmniAIHub
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            VersionText.Text = "Version " + (ver?.ToString(3) ?? "1.0.0");
        }

        private void DeveloperPage_Click(object sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.DeveloperPage);
        private void PrivacyPolicy_Click(object sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.PrivacyPolicy);
        private void DataFolder_Click(object sender, RoutedEventArgs e) => AppLinks.Open(MainWindow.AppDataDir);
        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
