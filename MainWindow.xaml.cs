using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace OmniAIHub
{
    public partial class MainWindow : Window
    {
        public static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OmniAIHub");

        private static readonly string SettingsFilePath = Path.Combine(AppDataDir, "settings.json");

        private AppUserSettings _settings = new();
        private readonly Dictionary<string, WebView2> _webViews = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _initializedIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _lastSyncedByPair = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _warnedDuplicatePairs = new(StringComparer.OrdinalIgnoreCase);
        private string _lastSyncLog = "No sync performed yet.";
        private bool _splitViewActive = false;
        private string? _splitRightTabId = null;
        private SyncBrainService? _brain;
        private TrayIconManager? _tray;
        private bool _isExiting = false;

        public MainWindow()
        {
            InitializeComponent();
            Directory.CreateDirectory(AppDataDir);
            Directory.CreateDirectory(Path.Combine(AppDataDir, "Profiles"));

            LoadUserSettings();

            string assetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");
            ApplyWindowIcon(assetsDir);
            _tray = new TrayIconManager(this, assetsDir);

            StateChanged += MainWindow_StateChanged;
            Closing += MainWindow_Closing;
            Loaded += MainWindow_Loaded;
            Closed += (_, _) =>
            {
                SaveUserSettings();
                _tray?.Dispose();
                _brain?.Dispose();
            };
        }


        private void ApplyWindowIcon(string assetsDir)
        {
            try
            {
                string? iconPath = new[]
                {
                    Path.Combine(assetsDir, "app.ico"),
                    Path.Combine(assetsDir, "OmniAIHub.ico"),
                    Path.Combine(assetsDir, "Square44x44Logo.png"),
                    Path.Combine(assetsDir, "StoreLogo.png")
                }.FirstOrDefault(File.Exists)
                ?? Directory.EnumerateFiles(assetsDir, "*.ico").FirstOrDefault()
                ?? Directory.EnumerateFiles(assetsDir, "*.png").FirstOrDefault();

                if (!string.IsNullOrEmpty(iconPath))
                    Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
            }
            catch { }
        }

        private void LoadUserSettings()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    _settings = JsonSerializer.Deserialize<AppUserSettings>(json) ?? new AppUserSettings();
                }
            }
            catch
            {
                _settings = new AppUserSettings();
            }

            if (_settings.Tabs == null || _settings.Tabs.Count == 0)
            {
                _settings.Tabs = DefaultProviders.GetDefaults();
                SaveUserSettings();
            }
        }

        private void SaveUserSettings()
        {
            try
            {
                Directory.CreateDirectory(AppDataDir);
                string json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFilePath, json);
            }
            catch { }
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _brain = new SyncBrainService(AppContext.BaseDirectory);
            RebuildTabsAndDropdowns();

            var enabled = _settings.Tabs.Where(t => t.Enabled).Take(3).ToList();
            StatusText.Text = $"{_brain.StatusSummary} | Loading primary AI tabs...";
            await Task.WhenAll(enabled.Select(t => EnsureTabLoadedAsync(t)));
            StatusText.Text = $"{_brain.StatusSummary} | Ready ({_settings.Tabs.Count(t => t.Enabled)} AIs configured)";
        }

        private void RebuildTabsAndDropdowns()
        {
            string? currentTabId = (ProviderTabs.SelectedItem as TabItem)?.Tag?.ToString();
            string? currentFromId = (SourceProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            string? currentToId = (TargetProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();

            ProviderTabs.Items.Clear();
            SourceProviderCombo.Items.Clear();
            TargetProviderCombo.Items.Clear();

            var enabledTabs = _settings.Tabs.Where(t => t.Enabled).ToList();
            if (enabledTabs.Count == 0 && _settings.Tabs.Count > 0)
            {
                _settings.Tabs[0].Enabled = true;
                enabledTabs.Add(_settings.Tabs[0]);
            }

            foreach (var tab in enabledTabs)
            {
                var ti = new TabItem
                {
                    Header = $"  {tab.Name}  ",
                    Tag = tab.Id,
                    AllowDrop = true
                };
                System.Windows.Automation.AutomationProperties.SetName(ti, tab.Name);
                ti.PreviewMouseMove += TabItem_PreviewMouseMove;
                ti.Drop += TabItem_Drop;
                ProviderTabs.Items.Add(ti);

                SourceProviderCombo.Items.Add(new ComboBoxItem { Content = tab.Name, Tag = tab.Id });
                TargetProviderCombo.Items.Add(new ComboBoxItem { Content = tab.Name, Tag = tab.Id });

                if (!_webViews.ContainsKey(tab.Id))
                {
                    var wv = new WebView2 { Visibility = Visibility.Hidden };
                    _webViews[tab.Id] = wv;
                    WebViewHostGrid.Children.Add(wv);
                }
            }

            TargetProviderCombo.Items.Add(new ComboBoxItem { Content = "All Loaded", Tag = "all" });

            SelectTabById(currentTabId ?? enabledTabs.First().Id);
            SelectComboByTag(SourceProviderCombo, currentFromId ?? enabledTabs.First().Id);
            SelectComboByTag(TargetProviderCombo, currentToId ?? (enabledTabs.Count > 1 ? enabledTabs[1].Id : enabledTabs.First().Id));
            RefreshPaneVisibility();
        }

        private void TabItem_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && sender is TabItem tab)
            {
                DragDrop.DoDragDrop(tab, tab, System.Windows.DragDropEffects.Move);
            }
        }

        private void TabItem_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (sender is TabItem targetTab && e.Data.GetData(typeof(TabItem)) is TabItem sourceTab && sourceTab != targetTab)
            {
                string? srcId = sourceTab.Tag?.ToString();
                string? dstId = targetTab.Tag?.ToString();
                var srcProfile = _settings.Tabs.FirstOrDefault(t => t.Id == srcId);
                var dstProfile = _settings.Tabs.FirstOrDefault(t => t.Id == dstId);
                if (srcProfile != null && dstProfile != null)
                {
                    int srcIdx = _settings.Tabs.IndexOf(srcProfile);
                    int dstIdx = _settings.Tabs.IndexOf(dstProfile);
                    _settings.Tabs.RemoveAt(srcIdx);
                    _settings.Tabs.Insert(dstIdx, srcProfile);
                    SaveUserSettings();
                    RebuildTabsAndDropdowns();
                    SelectTabById(srcProfile.Id);
                    StatusText.Text = $"Moved tab '{srcProfile.Name}'.";
                }
            }
        }

        private async Task EnsureTabLoadedAsync(AiTabProfile profile)
        {
            if (!_webViews.TryGetValue(profile.Id, out var view))
                return;
            if (_initializedIds.Contains(profile.Id))
                return;

            _initializedIds.Add(profile.Id);
            try
            {
                string profilePath = Path.Combine(AppDataDir, "Profiles", profile.Id);
                Directory.CreateDirectory(profilePath);
                var env = await CoreWebView2Environment.CreateAsync(userDataFolder: profilePath);
                await view.EnsureCoreWebView2Async(env);

                view.CoreWebView2.SourceChanged += (_, _) =>
                {
                    string current = view.CoreWebView2.Source;
                    if (!string.IsNullOrWhiteSpace(current) && current.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        profile.LastUrl = current;
                        SaveUserSettings();
                    }
                };

                string url = !string.IsNullOrWhiteSpace(profile.LastUrl) ? profile.LastUrl : profile.Url;
                if (!string.IsNullOrWhiteSpace(url))
                {
                    var navTcs = new TaskCompletionSource<bool>();
                    void OnNavDone(object? s, CoreWebView2NavigationCompletedEventArgs args)
                    {
                        view.CoreWebView2.NavigationCompleted -= OnNavDone;
                        navTcs.TrySetResult(args.IsSuccess);
                    }
                    view.CoreWebView2.NavigationCompleted += OnNavDone;
                    view.CoreWebView2.Navigate(url);
                    await Task.WhenAny(navTcs.Task, Task.Delay(5000));
                    await Task.Delay(700);
                }
            }
            catch (Exception ex)
            {
                _initializedIds.Remove(profile.Id);
                StatusText.Text = $"Failed loading {profile.Name}: {ex.Message}";
            }
        }

        private async void ProviderTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProviderTabs.SelectedItem is TabItem tab && tab.Tag is string id)
            {
                var profile = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (profile != null)
                {
                    RefreshPaneVisibility();
                    await EnsureTabLoadedAsync(profile);
                }
            }
        }

        private void RefreshPaneVisibility()
        {
            string? activeId = (ProviderTabs.SelectedItem as TabItem)?.Tag?.ToString();

            foreach (var kv in _webViews)
            {
                bool isLeft = kv.Key.Equals(activeId, StringComparison.OrdinalIgnoreCase);
                bool isRight = _splitViewActive && kv.Key.Equals(_splitRightTabId, StringComparison.OrdinalIgnoreCase) && !isLeft;

                if (isRight)
                {
                    if (WebViewHostGrid.Children.Contains(kv.Value)) WebViewHostGrid.Children.Remove(kv.Value);
                    if (!SplitRightHostGrid.Children.Contains(kv.Value)) SplitRightHostGrid.Children.Add(kv.Value);
                    kv.Value.Visibility = Visibility.Visible;
                }
                else
                {
                    if (SplitRightHostGrid.Children.Contains(kv.Value)) SplitRightHostGrid.Children.Remove(kv.Value);
                    if (!WebViewHostGrid.Children.Contains(kv.Value)) WebViewHostGrid.Children.Add(kv.Value);
                    kv.Value.Visibility = isLeft ? Visibility.Visible : Visibility.Hidden;
                }
            }

            SplitterCol.Width = _splitViewActive ? new GridLength(4) : new GridLength(0);
            RightPaneCol.Width = _splitViewActive ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        }

        private async void SplitViewButton_Click(object sender, RoutedEventArgs e)
        {
            _splitViewActive = !_splitViewActive;
            if (_splitViewActive)
            {
                string? activeId = (ProviderTabs.SelectedItem as TabItem)?.Tag?.ToString();
                string? targetId = (TargetProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
                if (string.IsNullOrWhiteSpace(targetId) || targetId == "all" || targetId == activeId)
                    targetId = _settings.Tabs.FirstOrDefault(t => t.Enabled && t.Id != activeId)?.Id;

                _splitRightTabId = targetId;
                var rightProfile = _settings.Tabs.FirstOrDefault(t => t.Id == _splitRightTabId);
                if (rightProfile != null) await EnsureTabLoadedAsync(rightProfile);
                StatusText.Text = rightProfile != null ? $"Split View ON (Right: {rightProfile.Name})" : "Split View ON";
            }
            else
            {
                _splitRightTabId = null;
                StatusText.Text = "Split View OFF";
            }
            RefreshPaneVisibility();
        }

        private void SleepTabButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProviderTabs.SelectedItem is TabItem tab && tab.Tag is string id && _webViews.TryGetValue(id, out var view))
            {
                if (WebViewHostGrid.Children.Contains(view)) WebViewHostGrid.Children.Remove(view);
                if (SplitRightHostGrid.Children.Contains(view)) SplitRightHostGrid.Children.Remove(view);
                view.Dispose();
                _initializedIds.Remove(id);

                var fresh = new WebView2 { Visibility = Visibility.Visible };
                _webViews[id] = fresh;
                WebViewHostGrid.Children.Add(fresh);
                StatusText.Text = "Tab hibernated to free RAM. Click Reload or switch back to wake it.";
            }
        }

        private void SelectTabById(string id)
        {
            foreach (var item in ProviderTabs.Items)
            {
                if (item is TabItem tab && string.Equals(tab.Tag?.ToString(), id, StringComparison.OrdinalIgnoreCase))
                {
                    ProviderTabs.SelectedItem = tab;
                    break;
                }
            }
        }

        private static void SelectComboByTag(System.Windows.Controls.ComboBox combo, string tag)
        {
            foreach (var item in combo.Items)
            {
                if (item is ComboBoxItem cbi && string.Equals(cbi.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedItem = cbi;
                    break;
                }
            }
        }

        private void OpenSettings(bool openProvidersTab)
        {
            var dlg = new SettingsWindow(_settings, openProvidersTab) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                _settings = dlg.ResultSettings;
                SaveUserSettings();
                RebuildTabsAndDropdowns();
                StatusText.Text = "Settings & AI tabs updated.";
            }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e) => OpenSettings(false);
        private void QuickAddAiButton_Click(object sender, RoutedEventArgs e) => OpenSettings(true);

        private void SwapButton_Click(object sender, RoutedEventArgs e)
        {
            string? srcId = (SourceProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            string? dstId = (TargetProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            if (string.IsNullOrWhiteSpace(srcId) || string.IsNullOrWhiteSpace(dstId) || dstId == "all")
            {
                StatusText.Text = "Select a specific 'To:' AI to rotate.";
                return;
            }
            SelectComboByTag(SourceProviderCombo, dstId);
            SelectComboByTag(TargetProviderCombo, srcId);
            StatusText.Text = "Rotated From <-> To.";
        }

        private async void ReloadTabButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProviderTabs.SelectedItem is TabItem tab && tab.Tag is string id)
            {
                var profile = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (profile == null) return;
                if (!_initializedIds.Contains(id))
                    await EnsureTabLoadedAsync(profile);
                else if (_webViews.TryGetValue(id, out var view))
                    view.CoreWebView2?.Reload();
                StatusText.Text = $"Reloaded {profile.Name}.";
            }
        }

        private void NewChatButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProviderTabs.SelectedItem is TabItem tab && tab.Tag is string id)
            {
                var profile = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (profile != null && _webViews.TryGetValue(id, out var view) && view.CoreWebView2 != null)
                {
                    profile.LastUrl = profile.Url;
                    SaveUserSettings();
                    view.CoreWebView2.Navigate(profile.Url);
                    StatusText.Text = $"Started fresh chat in {profile.Name}.";
                }
            }
        }

        private void SyncLogButton_Click(object sender, RoutedEventArgs e)
        {
            var res = System.Windows.MessageBox.Show(
                _lastSyncLog + "\n\nCopy last synced text to clipboard?",
                "OmniAI Hub - Last Sync Log",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);
            if (res == MessageBoxResult.Yes && !string.IsNullOrWhiteSpace(_lastSyncLog))
            {
                try { System.Windows.Clipboard.SetText(_lastSyncLog); } catch { }
            }
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (_isExiting) return;
            if (WindowState == WindowState.Minimized && _settings.MinimizeToTray)
            {
                Hide();
                StatusText.Text = "Hidden to notification tray.";
            }
        }

        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            SaveUserSettings();
            if (!_isExiting && _settings.HideOnClose)
            {
                e.Cancel = true;
                WindowState = WindowState.Normal;
                Hide();
                StatusText.Text = "Running in notification tray. Use tray menu -> Exit to quit.";
            }
        }

        public void ExitApplicationFromTray()
        {
            _isExiting = true;
            SaveUserSettings();
            Show();
            WindowState = WindowState.Normal;
            System.Windows.Application.Current.Shutdown();
        }

        private async void SyncNowButton_Click(object sender, RoutedEventArgs e)
        {
            string? srcId = (SourceProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            string? dstChoice = (TargetProviderCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            bool lastReplyOnly = ((SyncModeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "last") == "last";

            var srcProfile = _settings.Tabs.FirstOrDefault(t => t.Id == srcId);
            if (srcProfile == null || !_webViews.TryGetValue(srcProfile.Id, out var srcView))
            {
                StatusText.Text = "Select a valid 'From:' AI.";
                return;
            }

            await EnsureTabLoadedAsync(srcProfile);

            var targets = dstChoice == "all"
                ? _settings.Tabs.Where(t => t.Enabled && t.Id != srcProfile.Id && _initializedIds.Contains(t.Id)).ToList()
                : _settings.Tabs.Where(t => t.Id == dstChoice && t.Id != srcProfile.Id).ToList();

            if (targets.Count == 0)
            {
                StatusText.Text = $"Pick a different 'To:' AI than {srcProfile.Name}.";
                return;
            }

            StatusText.Text = $"Reading from {srcProfile.Name}...";
            string transcript = await WebViewBridge.ExtractTranscriptAsync(
                srcView, srcProfile.ProviderType, srcProfile.Name, lastReplyOnly, _settings.MaxSyncChars);

            if (string.IsNullOrWhiteSpace(transcript))
            {
                StatusText.Text = $"No messages found in {srcProfile.Name} tab yet.";
                return;
            }

            string pairKey = $"{srcProfile.Id}->{string.Join(",", targets.Select(t => t.Id))}:{lastReplyOnly}";
            if (_lastSyncedByPair.TryGetValue(pairKey, out var prev) && prev == transcript)
            {
                if (!_warnedDuplicatePairs.Contains(pairKey))
                {
                    _warnedDuplicatePairs.Add(pairKey);
                    StatusText.Text = $"{srcProfile.Name} unchanged — click Sync Now again to force resend.";
                    return;
                }
            }
            _warnedDuplicatePairs.Remove(pairKey);

            var sb = new StringBuilder();
            sb.AppendLine($"[Synced from {srcProfile.Name}]");
            sb.AppendLine(transcript);
            string syncPacket = sb.ToString().Trim();
            _lastSyncLog = syncPacket;

            if (_settings.AutoSwitchTabOnSync)
                SelectTabById(targets[0].Id);

            var results = new List<string>();
            foreach (var target in targets)
            {
                await EnsureTabLoadedAsync(target);
                StatusText.Text = $"Sending {srcProfile.Name} -> {target.Name}...";
                string res = await WebViewBridge.InjectAndSendAsync(
                    _webViews[target.Id], target.Name, syncPacket, target.InputSelector, target.SendButtonSelector, _settings.AutoSendOnSync);
                results.Add(res);
                await Task.Delay(250);
            }

            _lastSyncedByPair[pairKey] = transcript;
            StatusText.Text = $"Synced [{srcProfile.Name}] -> {string.Join(" | ", results)}";
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string prompt = PromptBox.Text.Trim();
            if (string.IsNullOrEmpty(prompt))
            {
                StatusText.Text = "Enter a prompt first.";
                return;
            }

            var loadedTabs = _settings.Tabs.Where(t => t.Enabled && _initializedIds.Contains(t.Id)).ToList();
            StatusText.Text = $"Broadcasting to {loadedTabs.Count} loaded AI tabs...";

            var results = new List<string>();
            foreach (var tab in loadedTabs)
            {
                string r = await WebViewBridge.InjectAndSendAsync(
                    _webViews[tab.Id], tab.Name, prompt, tab.InputSelector, tab.SendButtonSelector, true);
                results.Add(r);
            }
            StatusText.Text = string.Join(" | ", results);
        }
    }
}
