using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace OmniAIHub
{
    public partial class SettingsWindow : Window
    {
        private readonly ObservableCollection<AiTabProfile> _tabs;
        public AppUserSettings ResultSettings { get; private set; }

        public SettingsWindow(AppUserSettings current, bool openProvidersTab = false)
        {
            InitializeComponent();
            var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            VersionText.Text = "Version " + (ver?.ToString(3) ?? "1.0.0");
            ResultSettings = new AppUserSettings
            {
                MinimizeToTray = current.MinimizeToTray,
                HideOnClose = current.HideOnClose,
                AutoSendOnSync = current.AutoSendOnSync,
                AutoSwitchTabOnSync = current.AutoSwitchTabOnSync,
                MaxSyncChars = current.MaxSyncChars > 0 ? current.MaxSyncChars : 14000,
                ShowBroadcastBar = current.ShowBroadcastBar,
                AccountLabelMode = current.AccountLabelMode == "email" ? "email" : "name",
                BroadcastTabIds = current.BroadcastTabIds == null ? null : new System.Collections.Generic.List<string>(current.BroadcastTabIds)
            };

            _tabs = new ObservableCollection<AiTabProfile>(current.Tabs.Select(t => new AiTabProfile
            {
                Id = t.Id,
                Name = t.Name,
                ProviderType = t.ProviderType,
                Url = t.Url,
                LastUrl = t.LastUrl,
                Enabled = t.Enabled,
                InputSelector = t.InputSelector,
                SendButtonSelector = t.SendButtonSelector,
                LastMessageSelector = t.LastMessageSelector,
                AccountName = t.AccountName,
                AccountEmail = t.AccountEmail
            }));

            TabsListBox.ItemsSource = _tabs;
            MinimizeToTrayBox.IsChecked = ResultSettings.MinimizeToTray;
            HideOnCloseBox.IsChecked = ResultSettings.HideOnClose;
            ShowBroadcastBarBox.IsChecked = ResultSettings.ShowBroadcastBar;
            AutoSendSyncBox.IsChecked = ResultSettings.AutoSendOnSync;
            AutoSwitchTabBox.IsChecked = ResultSettings.AutoSwitchTabOnSync;
            MaxCharsBox.Text = ResultSettings.MaxSyncChars.ToString();
            LabelModeCombo.SelectedIndex = ResultSettings.AccountLabelMode == "email" ? 1 : 0;
            AccountNameBox.IsEnabled = AccountEmailBox.IsEnabled = false;

            if (openProvidersTab) ShowPanel(ProvidersPanel);
            else ShowPanel(GeneralPanel);
        }

        private void ShowPanel(UIElement panel)
        {
            GeneralPanel.Visibility = panel == GeneralPanel ? Visibility.Visible : Visibility.Collapsed;
            ProvidersPanel.Visibility = panel == ProvidersPanel ? Visibility.Visible : Visibility.Collapsed;
            SyncPanel.Visibility = panel == SyncPanel ? Visibility.Visible : Visibility.Collapsed;
            AboutPanel.Visibility = panel == AboutPanel ? Visibility.Visible : Visibility.Collapsed;
        }

        private void NavGeneral_Click(object sender, RoutedEventArgs e) => ShowPanel(GeneralPanel);
        private void NavProviders_Click(object sender, RoutedEventArgs e) => ShowPanel(ProvidersPanel);
        private void NavSync_Click(object sender, RoutedEventArgs e) => ShowPanel(SyncPanel);
        private void NavAbout_Click(object sender, RoutedEventArgs e) => ShowPanel(AboutPanel);

        private bool _loadingDetails;

        private void TabsListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            _loadingDetails = true;
            if (TabsListBox.SelectedItem is AiTabProfile t)
            {
                AccountNameBox.IsEnabled = AccountEmailBox.IsEnabled = true;
                AccountNameBox.Text = t.AccountName;
                AccountEmailBox.Text = t.AccountEmail;
            }
            else
            {
                AccountNameBox.IsEnabled = AccountEmailBox.IsEnabled = false;
                AccountNameBox.Text = AccountEmailBox.Text = "";
            }
            _loadingDetails = false;
        }

        private void AccountBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (_loadingDetails || TabsListBox.SelectedItem is not AiTabProfile t) return;
            t.AccountName = AccountNameBox.Text.Trim();
            t.AccountEmail = AccountEmailBox.Text.Trim();
        }

        private void MoveUp_Click(object sender, RoutedEventArgs e)
        {
            int idx = TabsListBox.SelectedIndex;
            if (idx > 0)
            {
                _tabs.Move(idx, idx - 1);
                TabsListBox.SelectedIndex = idx - 1;
            }
        }

        private void MoveDown_Click(object sender, RoutedEventArgs e)
        {
            int idx = TabsListBox.SelectedIndex;
            if (idx >= 0 && idx < _tabs.Count - 1)
            {
                _tabs.Move(idx, idx + 1);
                TabsListBox.SelectedIndex = idx + 1;
            }
        }

        private void DuplicateAccount_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile src) return;
            var clone = new AiTabProfile
            {
                Id = $"{src.ProviderType}-{Guid.NewGuid().ToString("N")[..6]}",
                Name = src.Name,
                AccountName = string.IsNullOrWhiteSpace(src.AccountName) ? "Account 2" : src.AccountName + " 2",
                ProviderType = src.ProviderType,
                Url = src.Url,
                Enabled = true,
                InputSelector = src.InputSelector,
                SendButtonSelector = src.SendButtonSelector,
                LastMessageSelector = src.LastMessageSelector
            };
            _tabs.Add(clone);
            TabsListBox.SelectedItem = clone;
        }

        private void RemoveTab_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is AiTabProfile item && _tabs.Count > 1)
                _tabs.Remove(item);
        }

        private void AddCustomAi_Click(object sender, RoutedEventArgs e)
        {
            string name = NewAiNameBox.Text.Trim();
            string url = NewAiUrlBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url)) return;
            if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;

            string pType = "custom";
            string lower = url.ToLowerInvariant();
            if (lower.Contains("gemini.google")) pType = "gemini";
            else if (lower.Contains("chatgpt.com")) pType = "chatgpt";
            else if (lower.Contains("claude.ai")) pType = "claude";
            else if (lower.Contains("deepseek")) pType = "deepseek";
            else if (lower.Contains("mistral")) pType = "mistral";

            var tab = new AiTabProfile
            {
                Id = $"{pType}-{Guid.NewGuid().ToString("N")[..6]}",
                Name = name,
                ProviderType = pType,
                Url = url,
                Enabled = true
            };
            _tabs.Add(tab);
            TabsListBox.SelectedItem = tab;
        }

        private void OpenDeveloperPage_Click(object sender, RoutedEventArgs e)
        {
            AppLinks.Open(AppLinks.DeveloperPage);
        }

        private void OpenPrivacyPolicy_Click(object sender, RoutedEventArgs e)
        {
            AppLinks.Open(AppLinks.PrivacyPolicy);
        }

        private void OpenDataFolder_Click(object sender, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo { FileName = MainWindow.AppDataDir, UseShellExecute = true }); } catch { }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ResultSettings.MinimizeToTray = MinimizeToTrayBox.IsChecked == true;
            ResultSettings.HideOnClose = HideOnCloseBox.IsChecked == true;
            ResultSettings.ShowBroadcastBar = ShowBroadcastBarBox.IsChecked == true;
            ResultSettings.AutoSendOnSync = AutoSendSyncBox.IsChecked == true;
            ResultSettings.AutoSwitchTabOnSync = AutoSwitchTabBox.IsChecked == true;
            ResultSettings.MaxSyncChars = int.TryParse(MaxCharsBox.Text, out int c) && c >= 2000 ? c : 14000;
            ResultSettings.AccountLabelMode = (LabelModeCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag?.ToString() == "email" ? "email" : "name";
            ResultSettings.Tabs = _tabs.ToList();
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
