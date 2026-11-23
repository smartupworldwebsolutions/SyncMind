using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Orientation = System.Windows.Controls.Orientation;
using Cursors = System.Windows.Input.Cursors;
using RadioButton = System.Windows.Controls.RadioButton;
using Button = System.Windows.Controls.Button;
using ComboBox = System.Windows.Controls.ComboBox;
using TextBox = System.Windows.Controls.TextBox;
using Cursor = System.Windows.Input.Cursor;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OmniAIHub
{
    public partial class SettingsWindow : Window
    {
        private readonly ObservableCollection<AiTabProfile> _tabs;
        private readonly Func<string, Task<string>>? _clearSession;
        private readonly Func<string, Task<string>>? _openDevTools;
        private readonly Func<string, Task<string>>? _clearCache;
        private readonly HashSet<string> _savedIds;
        private bool _loadingDetails;
        private readonly string _origTheme, _origAccent; private readonly int _origScale;
        private string _theme, _accent; private int _scale;
        private bool _saved;

        public AppUserSettings ResultSettings { get; private set; }

        public SettingsWindow(AppUserSettings current, bool openProvidersTab = false,
                              Func<string, Task<string>>? clearSession = null, Func<string, Task<string>>? openDevTools = null,
                              Func<string, Task<string>>? clearCache = null)
        {
            InitializeComponent();
            _clearSession = clearSession;
            _openDevTools = openDevTools;
            _clearCache = clearCache;
            foreach (int z in new[] { 80, 90, 100, 110, 125, 150 }) ZoomCombo.Items.Add(new ComboBoxItem { Content = z + "%", Tag = z });
            _savedIds = new HashSet<string>(current.Tabs.Select(t => t.Id));


            // The dialog edits COPIES; nothing changes until Save. Every new setting must be copied here AND saved in Save_Click.
            ResultSettings = new AppUserSettings
            {
                MinimizeToTray = current.MinimizeToTray,
                HideOnClose = current.HideOnClose,
                AutoSendOnSync = current.AutoSendOnSync,
                AutoSwitchTabOnSync = current.AutoSwitchTabOnSync,
                MaxSyncChars = current.MaxSyncChars > 0 ? current.MaxSyncChars : 14000,
                ShowBroadcastBar = current.ShowBroadcastBar,
                SettingsVersion = current.SettingsVersion,
                LayoutMode = current.LayoutMode == "compact" ? "compact" : "default",
                ThemeName = current.ThemeName, AccentName = current.AccentName, UiScalePercent = current.UiScalePercent,
                SkipCloseConfirmForUnloaded = current.SkipCloseConfirmForUnloaded,
                PreloadTabsInBackground = current.PreloadTabsInBackground,
                ClosedTabIds = new List<string>(current.ClosedTabIds ?? new List<string>()),
                SyncWrapper = current.SyncWrapper,
                GlobalHotkeyEnabled = current.GlobalHotkeyEnabled,
                GlobalHotkey = current.GlobalHotkey,
                AccountLabelMode = current.AccountLabelMode == "email" ? "email" : "name",
                BroadcastTabIds = current.BroadcastTabIds == null ? null : new List<string>(current.BroadcastTabIds)
            };
            _tabs = new ObservableCollection<AiTabProfile>(current.Tabs.Select(t => t.Clone()));

            TabsListBox.ItemsSource = _tabs;
            TabsOrderList.ItemsSource = _tabs;
            MinimizeToTrayBox.IsChecked = ResultSettings.MinimizeToTray;
            HideOnCloseBox.IsChecked = ResultSettings.HideOnClose;
            ShowBroadcastBarBox.IsChecked = ResultSettings.ShowBroadcastBar;
            SkipConfirmBox.IsChecked = ResultSettings.SkipCloseConfirmForUnloaded;
            PreloadBox.IsChecked = ResultSettings.PreloadTabsInBackground;
            LayoutCompactRadio.IsChecked = ResultSettings.LayoutMode == "compact";
            LayoutDefaultRadio.IsChecked = ResultSettings.LayoutMode != "compact";
            HotkeyEnabledBox.IsChecked = ResultSettings.GlobalHotkeyEnabled;
            HotkeyCombo.SelectedIndex = 0;
            for (int i = 0; i < HotkeyCombo.Items.Count; i++)
                if (string.Equals(((ComboBoxItem)HotkeyCombo.Items[i]).Content?.ToString(), ResultSettings.GlobalHotkey, StringComparison.OrdinalIgnoreCase)) HotkeyCombo.SelectedIndex = i;
            AutoSendSyncBox.IsChecked = ResultSettings.AutoSendOnSync;
            AutoSwitchTabBox.IsChecked = ResultSettings.AutoSwitchTabOnSync;
            MaxCharsBox.Text = ResultSettings.MaxSyncChars.ToString();
            LabelModeCombo.SelectedIndex = ResultSettings.AccountLabelMode == "email" ? 1 : 0;
            ShowDetails(null);
            _theme = _origTheme = current.ThemeName; _accent = _origAccent = current.AccentName; _scale = _origScale = current.UiScalePercent;
            BuildDesignPickers();
            Closed += (_, _) => { if (!_saved) ThemeManager.Apply(_origTheme, _origAccent, _origScale); };   // Cancel = undo the live preview

            if (openProvidersTab)
            {
                ShowPanel(ProvidersPanel);
            }
            else ShowPanel(GeneralPanel);
        }

        private void ShowPanel(UIElement panel)
        {
            GeneralPanel.Visibility = panel == GeneralPanel ? Visibility.Visible : Visibility.Collapsed;
            ProvidersPanel.Visibility = panel == ProvidersPanel ? Visibility.Visible : Visibility.Collapsed;
            TabsPanel.Visibility = panel == TabsPanel ? Visibility.Visible : Visibility.Collapsed;
            SyncPanel.Visibility = panel == SyncPanel ? Visibility.Visible : Visibility.Collapsed;
            DesignPanel.Visibility = panel == DesignPanel ? Visibility.Visible : Visibility.Collapsed;
            if (panel == DesignPanel) BuildDotColours();
        }

        private void NavGeneral_Click(object sender, RoutedEventArgs e) => ShowPanel(GeneralPanel);
        private void NavProviders_Click(object sender, RoutedEventArgs e) => ShowPanel(ProvidersPanel);
        private void NavTabs_Click(object sender, RoutedEventArgs e) => ShowPanel(TabsPanel);
        private void NavDesign_Click(object sender, RoutedEventArgs e) => ShowPanel(DesignPanel);
        private void NavSync_Click(object sender, RoutedEventArgs e) => ShowPanel(SyncPanel);

        private void Info(string text) { ProvidersInfo.Text = text; TabsInfo.Text = text; }

        // ---------- Selected tab details ----------
        private void ShowDetails(AiTabProfile? t)
        {
            _loadingDetails = true;
            DetailsGrid.IsEnabled = t != null;
            TabLookGrid.IsEnabled = t != null;
            NameBox.Text = t?.Name ?? "";
            UrlBox.Text = t?.Url ?? "";
            AccountNameBox.Text = t?.AccountName ?? "";
            AccountEmailBox.Text = t?.AccountEmail ?? "";
            InputSelBox.Text = t?.InputSelector ?? "";
            SendSelBox.Text = t?.SendButtonSelector ?? "";
            ReplySelBox.Text = t?.LastMessageSelector ?? "";
            CssBox.Text = t?.CustomCss ?? "";
            ZoomCombo.SelectedIndex = 2;
            for (int i = 0; i < ZoomCombo.Items.Count; i++)
                if (t != null && (int)((ComboBoxItem)ZoomCombo.Items[i]).Tag == t.ZoomPercent) ZoomCombo.SelectedIndex = i;
            _loadingDetails = false;
            // label mode applies to all tabs, keep it usable
            LabelModeCombo.IsEnabled = true;
        }

        private void TabsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
            ShowDetails(TabsListBox.SelectedItem as AiTabProfile);

        private void Detail_Changed(object sender, TextChangedEventArgs e)
        {
            if (_loadingDetails || TabsListBox.SelectedItem is not AiTabProfile t) return;
            if (!string.IsNullOrWhiteSpace(NameBox.Text)) t.Name = NameBox.Text.Trim();
            t.Url = UrlBox.Text.Trim();
            t.AccountName = AccountNameBox.Text.Trim();
            t.AccountEmail = AccountEmailBox.Text.Trim();
            t.InputSelector = InputSelBox.Text.Trim();
            t.SendButtonSelector = SendSelBox.Text.Trim();
            t.LastMessageSelector = ReplySelBox.Text.Trim();
            t.CustomCss = CssBox.Text;
        }

        private void Zoom_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loadingDetails || TabsListBox.SelectedItem is not AiTabProfile t) return;
            if (ZoomCombo.SelectedItem is ComboBoxItem item && item.Tag is int z) t.ZoomPercent = z;
        }

        private void ResetSelectors_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile t) return;
            var d = DefaultProviders.DefaultFor(t.ProviderType);
            t.InputSelector = d.InputSelector;
            t.SendButtonSelector = d.SendButtonSelector;
            t.LastMessageSelector = d.LastMessageSelector;
            ShowDetails(t);
            Info($"Selectors for {t.Name} reset to the built-in ones.");
        }

        // ---------- List buttons ----------
        private void ShowAllTabs_Click(object sender, RoutedEventArgs e)
        {
            foreach (var t in _tabs) t.Enabled = true;
            TabsOrderList.Items.Refresh();
            Info("All accounts will show as tabs.");
        }

        private void MoveUp_Click(object sender, RoutedEventArgs e)
        {
            int idx = TabsListBox.SelectedIndex;
            if (idx > 0) { _tabs.Move(idx, idx - 1); TabsListBox.SelectedIndex = idx - 1; }
        }

        private void MoveDown_Click(object sender, RoutedEventArgs e)
        {
            int idx = TabsListBox.SelectedIndex;
            if (idx >= 0 && idx < _tabs.Count - 1) { _tabs.Move(idx, idx + 1); TabsListBox.SelectedIndex = idx + 1; }
        }

        private void DuplicateAccount_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile src) { Info("Select a tab first."); return; }
            var clone = src.Clone();
            clone.Id = $"{src.ProviderType}-{Guid.NewGuid().ToString("N")[..6]}";
            clone.LastUrl = "";
            clone.Enabled = true;
            clone.AccountEmail = "";
            clone.AccountName = string.IsNullOrWhiteSpace(src.AccountName) ? "Account 2" : src.AccountName + " 2";
            _tabs.Insert(_tabs.IndexOf(src) + 1, clone);
            TabsListBox.SelectedItem = clone;
            Info($"Added a second {src.Name} account with its own login. Rename it below.");
        }

        private void RemoveTab_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile item) return;
            if (_tabs.Count <= 1) { Info("At least one AI tab must stay."); return; }
            if (System.Windows.MessageBox.Show(this, $"Remove the {item.Name} account {item.AccountName} from OmniAI Hub?\n\nTo only hide its tab, untick it in Tabs instead - the account and its login stay.",
                    "Remove account", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _tabs.Remove(item);
        }

        private async void ClearSession_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile t) { Info("Select a tab first."); return; }
            if (_clearSession == null) return;
            if (System.Windows.MessageBox.Show(this, $"Log out of {t.Name} and delete this tab's cookies and saved site data?\n\nOther tabs are not affected.",
                    "Clear session", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            Info(await _clearSession(t.Id));
        }

        private async void ClearCache_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile t) { Info("Select a tab first."); return; }
            if (!_savedIds.Contains(t.Id)) { Info("This tab is new - press Save & Apply first."); return; }
            if (_clearCache != null) Info(await _clearCache(t.Id));
        }

        private async void DevTools_Click(object sender, RoutedEventArgs e)
        {
            if (TabsListBox.SelectedItem is not AiTabProfile t) { Info("Select a tab first."); return; }
            if (!_savedIds.Contains(t.Id)) { Info("This tab is new - press Save & Apply first."); return; }
            if (_openDevTools != null) Info(await _openDevTools(t.Id));
        }

        private void AddAi_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new AddAiWindow(_tabs) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.Result.Count == 0) return;
            foreach (var t in dlg.Result) _tabs.Add(t);
            TabsListBox.SelectedItem = dlg.Result[^1];
            TabsListBox.ScrollIntoView(dlg.Result[^1]);
            Info($"Added {dlg.Result.Count} AI tab{(dlg.Result.Count == 1 ? "" : "s")}. Press Save & Apply, then sign in inside the tab (it opens ready for login).");
        }

        // ---------- Design: themes, accent, text size, dot colours ----------
        private static System.Windows.Media.Brush B(string hex) => new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(hex));

        private void Preview() => ThemeManager.Apply(_theme, _accent, _scale);

        private void BuildDesignPickers()
        {
            ThemePanel.Children.Clear();
            foreach (var th in ThemeManager.Themes)
            {
                var sw = new StackPanel { Orientation = Orientation.Horizontal };
                sw.Children.Add(new Border { Width = 34, Height = 22, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 8, 0), Background = B(ThemeManager.PreviewBg(th)),
                    BorderBrush = B(ThemeManager.PreviewPanel(th)), BorderThickness = new Thickness(5, 5, 0, 0) });
                sw.Children.Add(new TextBlock { Text = th.Label, VerticalAlignment = VerticalAlignment.Center });
                var b = new RadioButton { GroupName = "Theme", Content = sw, Margin = new Thickness(0, 0, 16, 8), Foreground = Brushes.White, IsChecked = th.Id == _theme, Width = 190, Tag = th.Id };
                b.Checked += (_, _) => { _theme = th.Id; Preview(); };
                ThemePanel.Children.Add(b);
            }

            AccentPanel.Children.Clear();
            var auto = new RadioButton { GroupName = "Accent", Content = "Theme's own", Margin = new Thickness(0, 0, 14, 8), Foreground = Brushes.White, IsChecked = _accent == "auto" };
            auto.Checked += (_, _) => { _accent = "auto"; Preview(); };
            AccentPanel.Children.Add(auto);
            foreach (var ac in ThemeManager.Accents)
            {
                var sw = new StackPanel { Orientation = Orientation.Horizontal };
                sw.Children.Add(new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 6, 0), Background = B(ThemeManager.AccentPreview(ac)) });
                sw.Children.Add(new TextBlock { Text = ac.Label, VerticalAlignment = VerticalAlignment.Center });
                var b = new RadioButton { GroupName = "Accent", Content = sw, Margin = new Thickness(0, 0, 14, 8), Foreground = Brushes.White, IsChecked = _accent == ac.Id };
                b.Checked += (_, _) => { _accent = ac.Id; Preview(); };
                AccentPanel.Children.Add(b);
            }

            ScalePanel.Children.Clear();
            for (int i = 0; i < ThemeManager.Scales.Length; i++)
            {
                int pct = (int)Math.Round(ThemeManager.Scales[i] * 100);
                var b = new RadioButton { GroupName = "Scale", Content = $"{ThemeManager.ScaleLabels[i]} ({pct}%)", Margin = new Thickness(0, 0, 16, 8), Foreground = Brushes.White, IsChecked = pct == _scale || (i == 1 && !ThemeManager.Scales.Any(x => (int)Math.Round(x * 100) == _scale)) };
                b.Checked += (_, _) => { _scale = pct; };
                ScalePanel.Children.Add(b);
            }
            ScalePanel.Children.Add(new TextBlock { Text = "(size applies after Save & Apply)", Foreground = Brushes.Gray, FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 8) });
        }

        private void BuildDotColours()
        {
            DotColoursPanel.Children.Clear();
            foreach (var tab in _tabs)
            {
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
                var name = new TextBlock { Text = string.IsNullOrWhiteSpace(tab.AccountName) ? tab.Name : tab.Name + " - " + tab.AccountName, Width = 220, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                row.Children.Add(name);
                var sw = new StackPanel { Orientation = Orientation.Horizontal };
                var none = DotButton(null, tab);
                sw.Children.Add(none);
                foreach (string hex in ThemeManager.DotColours) sw.Children.Add(DotButton(hex, tab));
                row.Children.Add(sw);
                DotColoursPanel.Children.Add(row);
            }
        }

        private System.Windows.Controls.Button DotButton(string? hex, AiTabProfile tab)
        {
            bool selected = string.Equals(tab.AccentColor, hex ?? "", StringComparison.OrdinalIgnoreCase) || (hex == null && string.IsNullOrEmpty(tab.AccentColor));
            var b = new System.Windows.Controls.Button
            {
                Width = 22, Height = 22, Margin = new Thickness(0, 0, 6, 0), Cursor = System.Windows.Input.Cursors.Hand, Focusable = false,
                ToolTip = hex ?? "Normal colour",
                Content = hex == null ? new TextBlock { Text = "⊘", Foreground = Brushes.White, FontSize = 13, Margin = new Thickness(0, -2, 0, 0) } : null,
                Background = hex == null ? (System.Windows.Media.Brush)FindResource("Panel2Brush") : B(hex),
                BorderBrush = selected ? Brushes.White : (System.Windows.Media.Brush)FindResource("Line2Brush"), BorderThickness = new Thickness(selected ? 2 : 1),
            };
            b.Click += (_, _) => { tab.AccentColor = hex ?? ""; BuildDotColours(); };
            return b;
        }

        // ---------- Export / Import ----------
        private class ProfilesBackup
        {
            public int Version { get; set; } = 1;
            public string App { get; set; } = "OmniAI Hub";
            public string AccountLabelMode { get; set; } = "name";
            public List<AiTabProfile> Tabs { get; set; } = new();
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Export AI tabs",
                FileName = $"omniaihub-tabs-{DateTime.Now:yyyy-MM-dd}.json",
                Filter = "JSON file (*.json)|*.json"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var backup = new ProfilesBackup
                {
                    AccountLabelMode = (LabelModeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "name",
                    Tabs = _tabs.Select(t => { var c = t.Clone(); c.LastUrl = ""; return c; }).ToList()
                };
                File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true }));
                Info($"Exported {backup.Tabs.Count} tabs. Logins are not included - you sign in again after importing.");
            }
            catch (Exception ex) { Info("Export failed: " + ex.Message); }
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Import AI tabs", Filter = "JSON file (*.json)|*.json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var backup = JsonSerializer.Deserialize<ProfilesBackup>(File.ReadAllText(dlg.FileName));
                var incoming = (backup?.Tabs ?? new List<AiTabProfile>())
                    .Where(t => !string.IsNullOrWhiteSpace(t.Id) && !string.IsNullOrWhiteSpace(t.Name) &&
                                Uri.TryCreate(t.Url, UriKind.Absolute, out var u) && (u.Scheme == "https" || u.Scheme == "http"))
                    .ToList();
                if (incoming.Count == 0) { Info("No valid AI tabs found in that file."); return; }

                int added = 0, replaced = 0;
                foreach (var t in incoming)
                {
                    t.LastUrl = "";
                    var existing = _tabs.FirstOrDefault(x => x.Id == t.Id);
                    if (existing != null) { _tabs[_tabs.IndexOf(existing)] = t; replaced++; }
                    else { _tabs.Add(t); added++; }
                }
                if (backup?.AccountLabelMode == "email") LabelModeCombo.SelectedIndex = 1;
                Info($"Imported: {added} new, {replaced} updated. Press Save & Apply to keep them.");
            }
            catch (Exception ex) { Info("Import failed - not a valid OmniAI Hub backup (" + ex.Message + ")."); }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var bad = _tabs.FirstOrDefault(t => !Uri.TryCreate(t.Url, UriKind.Absolute, out var u) || (u.Scheme != "https" && u.Scheme != "http"));
            if (bad != null)
            {
                ShowPanel(ProvidersPanel);
                TabsListBox.SelectedItem = bad;
                Info($"The web address of {bad.Name} is not valid. Fix it before saving.");
                return;
            }
            if (!_tabs.Any(t => t.Enabled)) _tabs[0].Enabled = true;

            ResultSettings.MinimizeToTray = MinimizeToTrayBox.IsChecked == true;
            ResultSettings.HideOnClose = HideOnCloseBox.IsChecked == true;
            ResultSettings.ShowBroadcastBar = ShowBroadcastBarBox.IsChecked == true;
            ResultSettings.SkipCloseConfirmForUnloaded = SkipConfirmBox.IsChecked == true;
            ResultSettings.PreloadTabsInBackground = PreloadBox.IsChecked == true;
            ResultSettings.ThemeName = _theme; ResultSettings.AccentName = _accent; ResultSettings.UiScalePercent = _scale;
            _saved = true;
            ResultSettings.LayoutMode = LayoutCompactRadio.IsChecked == true ? "compact" : "default";
            ResultSettings.GlobalHotkeyEnabled = HotkeyEnabledBox.IsChecked == true;
            ResultSettings.GlobalHotkey = (HotkeyCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Alt+Shift+Space";
            ResultSettings.AutoSendOnSync = AutoSendSyncBox.IsChecked == true;
            ResultSettings.AutoSwitchTabOnSync = AutoSwitchTabBox.IsChecked == true;
            ResultSettings.MaxSyncChars = int.TryParse(MaxCharsBox.Text, out int c) && c >= 2000 ? c : 14000;
            ResultSettings.AccountLabelMode = (LabelModeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() == "email" ? "email" : "name";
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
