using System.Windows;

namespace OmniAIHub
{
    /// <summary>Small dark Yes/No style question box (the standard MessageBox ignores our theme).</summary>
    public partial class ConfirmWindow : Window
    {
        public ConfirmWindow(string title, string body, string okText)
        {
            InitializeComponent();
            TitleText.Text = title;
            BodyText.Text = body;
            OkBtn.Content = okText;
        }

        private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
        private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        public static bool Ask(Window owner, string title, string body, string okText) =>
            new ConfirmWindow(title, body, okText) { Owner = owner }.ShowDialog() == true;
    }
}
