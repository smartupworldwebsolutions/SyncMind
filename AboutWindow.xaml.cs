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
            DevText.Text = AppLinks.DeveloperName;
            WebsiteRun.Text = AppLinks.Website.Replace("https://", "");
            EmailRun.Text = AppLinks.Email;
            PhoneText.Text = AppLinks.Phone;
            AddressText.Text = AppLinks.Address;
            PrivacyRun.Text = AppLinks.PrivacyPolicy.Replace("https://", "");
            DataPathText.Text = MainWindow.AppDataDir;
        }

        private void Copy(string text, string what)
        {
            try { System.Windows.Clipboard.SetText(text); InfoText.Text = what + " copied."; }
            catch { InfoText.Text = "Could not copy, try again."; }
        }

        private void Website_Click(object sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.Website);
        private void DeveloperPage_Click(object sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.DeveloperPage);
        private void PrivacyPolicy_Click(object sender, RoutedEventArgs e) => AppLinks.Open(AppLinks.PrivacyPolicy);
        private void Email_Click(object sender, RoutedEventArgs e) => AppLinks.Open("mailto:" + AppLinks.Email + "?subject=OmniAI%20Hub");
        private void CopyEmail_Click(object sender, RoutedEventArgs e) => Copy(AppLinks.Email, "Email");
        private void CopyPhone_Click(object sender, RoutedEventArgs e) => Copy(AppLinks.Phone, "Phone number");
        private void DataFolder_Click(object sender, RoutedEventArgs e) => AppLinks.Open(MainWindow.AppDataDir);
        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
