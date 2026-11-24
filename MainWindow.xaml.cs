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
using System.Windows.Interop;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace SyncMind
{
    public partial class MainWindow : Window
    {
        public static readonly string AppDataDir = MigrateAppData();

        /// <summary>The app was called OmniAI Hub before: move its data folder (tabs, logins, settings) to the new name once.</summary>
        private static string MigrateAppData()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string now = Path.Combine(local, "SyncMind");
            string old = Path.Combine(local, "OmniAIHub");
            try { if (!Directory.Exists(now) && Directory.Exists(old)) Directory.Move(old, now); } catch { }
            return now;
        }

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
        private bool _uiReady = false;
        private bool _updatingCombos = false;
        private bool _updatingPills = false;
        private System.Windows.Point _tabDragStart;
        private TabItem? _tabDragCandidate;
        private readonly Dictionary<string, System.Windows.Shapes.Ellipse> _tabDots = new(StringComparer.OrdinalIgnoreCase);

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
            SourceInitialized += (_, _) => UpdateCaptionState();
            LocationChanged += (_, _) => { if (WindowState == WindowState.Maximized) UpdateCaptionState(); };
            DpiChanged += (_, _) => UpdateCaptionState();
            Closed += (_, _) =>
            {
                SaveUserSettings();
                _tray?.Dispose();
                if (_hotkeyRegistered) UnregisterHotKey(new WindowInteropHelper(this).Handle, HotkeyId);
                _brain?.Dispose();
            };
        }


        private void ApplyWindowIcon(string assetsDir)
        {
            if (Icon != null) return;   // the XAML (embedded app.ico) already set it; this is only a fallback
            try
            {
                string? iconPath = new[]
                {
                    Path.Combine(assetsDir, "app.ico"),
                    Path.Combine(assetsDir, "SyncMind.ico"),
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
                if (_settings.SettingsVersion < 2)
                {
                    // v1.0 layout: the Broadcast bar starts hidden (Settings or Ctrl+B brings it back). Done once.
                    _settings.ShowBroadcastBar = false;
                    _settings.SettingsVersion = 2;
                    SaveUserSettings();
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
            UpdateCaptionState();   // a window that starts maximized must also be pulled back from the screen edge
            _brain = new SyncBrainService(AppContext.BaseDirectory);
            RebuildTabsAndDropdowns();
            _uiReady = true;
            FillWrapperCombo();
            ApplyLayoutMetrics();
            ApplyUiScale();
            ApplyBroadcastBar();
            UpdateHints();
            string? hotkeyError = ApplyGlobalHotkey();

            // Fast start: only the tab on screen loads now. The others open one by one in the background
            // (or at once when you click them, or Sync / Broadcast needs them).
            var active = _settings.Tabs.FirstOrDefault(t => t.Id == ActiveTabId) ?? _settings.Tabs.FirstOrDefault(t => t.Enabled);
            StatusText.Text = $"{_brain.StatusSummary} | Opening {active?.Name ?? "AI"}...";
            if (active != null) await EnsureTabLoadedAsync(active);
            StatusText.Text = hotkeyError ?? $"{_brain.StatusSummary} | Ready ({_settings.Tabs.Count(t => t.Enabled)} AIs configured)";
            if (_settings.PreloadTabsInBackground) await PreloadRemainingTabsAsync();
        }

        private async Task PreloadRemainingTabsAsync()
        {
            foreach (var t in _settings.Tabs.Where(x => x.Enabled).ToList())
            {
                await Task.Delay(600);
                if (_isExiting || !IsLoaded) return;
                if (!t.Enabled || _initializedIds.Contains(t.Id)) continue;
                try { await EnsureTabLoadedAsync(t); } catch { }
            }
        }

        private string? ActiveTabId => (ProviderTabs.SelectedItem as TabItem)?.Tag?.ToString();
        private static string? SelectedTag(System.Windows.Controls.ComboBox c) => (c.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        private List<AiTabProfile> EnabledTabs() => _settings.Tabs.Where(t => t.Enabled).ToList();

        private void RebuildTabsAndDropdowns()
        {
            string? currentTabId = ActiveTabId;
            string? currentFromId = SelectedTag(SourceProviderCombo);
            string? currentToId = SelectedTag(TargetProviderCombo);

            _updatingCombos = true;
            ProviderTabs.Items.Clear();
            _tabDots.Clear();
            _tabIconImages.Clear();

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
                    Header = BuildTabHeader(tab),
                    Tag = tab.Id,
                    AllowDrop = true,
                    Height = IsCompact ? 24 : 28,
                    ToolTip = $"{_settings.DisplayName(tab)} - drag to reorder, middle-click to hide"
                };
                if (IsCompact) ti.Padding = new Thickness(8, 0, 8, 0);
                System.Windows.Automation.AutomationProperties.SetName(ti, _settings.DisplayName(tab));
                ti.PreviewMouseLeftButtonDown += TabItem_PreviewMouseLeftButtonDown;
                ti.PreviewMouseMove += TabItem_PreviewMouseMove;
                ti.PreviewMouseDown += TabItem_PreviewMouseDown;
                ti.Drop += TabItem_Drop;
                ti.ContextMenu = BuildTabMenu(tab.Id);
                ProviderTabs.Items.Add(ti);

                if (!_webViews.ContainsKey(tab.Id))
                {
                    var wv = new WebView2 { Visibility = Visibility.Hidden };
                    _webViews[tab.Id] = wv;
                    WebViewHostGrid.Children.Add(wv);
                }
            }
            _updatingCombos = false;

            SelectTabById(currentTabId ?? enabledTabs.First().Id);
            _updatingCombos = true;
            FillSyncCombos(enabledTabs, currentFromId, currentToId);
            _updatingCombos = false;
            BuildBroadcastPills(enabledTabs);
            RefreshPaneVisibility();
            UpdateTabIndicators();
            UpdateHints();
        }

        // ---------- AI tab header: AI icon (or colour dot), name, account badge, close button ----------
        private readonly Dictionary<string, System.Windows.Controls.Image> _tabIconImages = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, System.Windows.Media.Imaging.BitmapSource> _tabIcons = new(StringComparer.OrdinalIgnoreCase);
        private static string IconDir => Path.Combine(AppDataDir, "Icons");
        private bool IsCompact => _settings.LayoutMode == "compact";

        private object BuildTabHeader(AiTabProfile tab)
        {
            bool compact = IsCompact;
            var panel = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            System.Windows.Media.Color accent;
            try { accent = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(DefaultProviders.DotColorFor(tab)); }
            catch { accent = System.Windows.Media.Colors.Gray; }
            double fade = _initializedIds.Contains(tab.Id) ? 1.0 : 0.5;
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = 9, Height = 9, Margin = new Thickness(0, 0, compact ? 0 : 7, 0), VerticalAlignment = VerticalAlignment.Center,
                Fill = new System.Windows.Media.SolidColorBrush(accent), Opacity = fade
            };
            var icon = new System.Windows.Controls.Image
            {
                Width = 16, Height = 16, Margin = new Thickness(0, 0, compact ? 0 : 7, 0), VerticalAlignment = VerticalAlignment.Center,
                Stretch = System.Windows.Media.Stretch.Uniform, Visibility = Visibility.Collapsed, Opacity = fade
            };
            System.Windows.Media.RenderOptions.SetBitmapScalingMode(icon, System.Windows.Media.BitmapScalingMode.HighQuality);
            _tabDots[tab.Id] = dot;
            _tabIconImages[tab.Id] = icon;
            var cached = GetCachedIcon(tab.Id);
            if (cached != null) { icon.Source = cached; icon.Visibility = Visibility.Visible; dot.Visibility = Visibility.Collapsed; }
            panel.Children.Add(icon);
            panel.Children.Add(dot);

            if (compact) return panel;   // icon only; the tab tooltip shows the name

            panel.Children.Add(new TextBlock { Text = tab.Name, VerticalAlignment = VerticalAlignment.Center });

            string label = _settings.LabelFor(tab);
            if (label.Length > 0 && !tab.Name.Contains(label, StringComparison.OrdinalIgnoreCase))
            {
                if (label.Length > 22) label = label[..21] + "…";
                panel.Children.Add(new Border
                {
                    Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2E3560")),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(6, 0, 6, 1),
                    Margin = new Thickness(7, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = label, FontSize = 11, FontWeight = FontWeights.Normal,
                        Foreground = System.Windows.Media.Brushes.White
                    }
                });
            }

            var close = new System.Windows.Controls.Button
            {
                Style = (Style)FindResource("TabCloseButton"),
                Tag = tab.Id,
                ToolTip = "Hide this tab (Ctrl+Shift+T brings it back)"
            };
            System.Windows.Automation.AutomationProperties.SetName(close, $"Hide tab {tab.Name}");
            close.Click += CloseTabButton_Click;
            panel.Children.Add(close);
            return panel;
        }

        private System.Windows.Media.Imaging.BitmapSource? GetCachedIcon(string id)
        {
            if (_tabIcons.TryGetValue(id, out var c)) return c;
            try
            {
                string f = Path.Combine(IconDir, id + ".png");
                if (File.Exists(f))
                {
                    var bmp = DecodeIcon(File.ReadAllBytes(f));
                    if (bmp != null) { _tabIcons[id] = bmp; return bmp; }
                }
            }
            catch { }
            return null;
        }

        private static System.Windows.Media.Imaging.BitmapSource? DecodeIcon(byte[] bytes)
        {
            try
            {
                using var ms = new MemoryStream(bytes);
                var bi = new System.Windows.Media.Imaging.BitmapImage();
                bi.BeginInit();
                bi.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bi.StreamSource = ms;
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch { return null; }
        }

        /// <summary>Takes the site's own icon (favicon) from the loaded page, shows it on the tab and keeps a copy for the next start.</summary>
        private async Task SaveFaviconAsync(string id, WebView2 view)
        {
            try
            {
                var core = view.CoreWebView2;
                if (core == null) return;
                using var stream = await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
                if (stream == null) return;
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                var bytes = ms.ToArray();
                if (bytes.Length < 64) return;
                var bmp = DecodeIcon(bytes);
                if (bmp == null) return;
                _tabIcons[id] = bmp;
                Directory.CreateDirectory(IconDir);
                File.WriteAllBytes(Path.Combine(IconDir, id + ".png"), bytes);
                if (_tabIconImages.TryGetValue(id, out var img))
                {
                    img.Source = bmp;
                    img.Visibility = Visibility.Visible;
                    if (_tabDots.TryGetValue(id, out var dot)) dot.Visibility = Visibility.Collapsed;
                }
            }
            catch { }
        }

        private void UpdateTabIndicators()
        {
            foreach (var kv in _tabDots)
            {
                double o = _initializedIds.Contains(kv.Key) ? 1.0 : 0.5;
                kv.Value.Opacity = o;
                if (_tabIconImages.TryGetValue(kv.Key, out var img)) img.Opacity = o;
            }
        }

        private void CloseTabButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is System.Windows.Controls.Button b && b.Tag is string id) HideTab(id);
        }

        private void HideTab(string id, bool confirm = true)
        {
            var profile = _settings.Tabs.FirstOrDefault(t => t.Id == id);
            if (profile == null) return;
            if (_settings.Tabs.Count(t => t.Enabled) <= 1)
            {
                StatusText.Text = "At least one AI tab must stay open.";
                return;
            }
            if (confirm)
            {
                bool loaded = _initializedIds.Contains(id);
                if (loaded || !_settings.SkipCloseConfirmForUnloaded)
                {
                    string body = loaded
                        ? $"The {_settings.DisplayName(profile)} tab is open and may have a chat in progress. Hiding it unloads the page. Your login is kept, and you can bring the tab back with Ctrl+Shift+T."
                        : $"Hide the {_settings.DisplayName(profile)} tab? You can bring it back with Ctrl+Shift+T.";
                    if (!ConfirmWindow.Ask(this, "Close this tab?", body, "Close Tab")) return;
                }
            }
            _settings.ClosedTabIds.Remove(id);
            _settings.ClosedTabIds.Add(id);
            if (_settings.ClosedTabIds.Count > 10) _settings.ClosedTabIds.RemoveAt(0);
            profile.Enabled = false;
            if (_splitRightTabId == id) { _splitViewActive = false; _splitRightTabId = null; }
            SaveUserSettings();
            RebuildTabsAndDropdowns();
            StatusText.Text = $"Hid the {profile.Name} tab. Press Ctrl+Shift+T to bring it back.";
        }

        /// <summary>Brings back the most recently hidden tab (Ctrl+Shift+T).</summary>
        private void ReopenClosedTab()
        {
            while (_settings.ClosedTabIds.Count > 0)
            {
                string id = _settings.ClosedTabIds[^1];
                _settings.ClosedTabIds.RemoveAt(_settings.ClosedTabIds.Count - 1);
                var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (p == null || p.Enabled) continue;
                p.Enabled = true;
                SaveUserSettings();
                RebuildTabsAndDropdowns();
                SelectTabById(p.Id);
                StatusText.Text = $"Brought back the {_settings.DisplayName(p)} tab.";
                return;
            }
            SaveUserSettings();
            StatusText.Text = "No closed tab to reopen.";
        }

        private void TabItem_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle && sender is TabItem t && t.Tag is string id)
            {
                e.Handled = true;
                HideTab(id);
            }
        }

        // ---------- drag to reorder (starts only after a real drag distance, so normal clicks never turn into drags) ----------
        private static bool IsInsideButton(object? source)
        {
            var d = source as DependencyObject;
            while (d != null && d is not TabItem)
            {
                if (d is System.Windows.Controls.Button) return true;
                d = d is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return false;
        }

        private void TabItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _tabDragStart = e.GetPosition(null);
            _tabDragCandidate = IsInsideButton(e.OriginalSource) ? null : sender as TabItem;
        }

        private void TabItem_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _tabDragCandidate == null || !ReferenceEquals(sender, _tabDragCandidate))
                return;
            var pos = e.GetPosition(null);
            if (Math.Abs(pos.X - _tabDragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(pos.Y - _tabDragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            var tab = _tabDragCandidate;
            _tabDragCandidate = null;
            DragDrop.DoDragDrop(tab, tab, System.Windows.DragDropEffects.Move);
        }

        // ---------- From / To dropdowns ----------
        private void FillSyncCombos(List<AiTabProfile> enabledTabs, string? fromId, string? toId)
        {
            string? activeId = ActiveTabId;
            SourceProviderCombo.Items.Clear();
            foreach (var tab in enabledTabs)
                SourceProviderCombo.Items.Add(new ComboBoxItem
                {
                    Content = _settings.DisplayName(tab) + (tab.Id == activeId ? " (Current)" : ""),
                    Tag = tab.Id
                });
            string from = enabledTabs.Any(t => t.Id == fromId) ? fromId! : (activeId ?? enabledTabs.First().Id);
            SelectComboByTag(SourceProviderCombo, from);
            FillTargetCombo(enabledTabs, toId);
        }

        // The "Paste into" list never contains the "Copy from" tab, so a chat can't be sent back to itself.
        private void FillTargetCombo(List<AiTabProfile> enabledTabs, string? toId)
        {
            string? activeId = ActiveTabId;
            string? fromId = SelectedTag(SourceProviderCombo);
            TargetProviderCombo.Items.Clear();
            var others = enabledTabs.Where(t => t.Id != fromId).ToList();
            foreach (var tab in others)
                TargetProviderCombo.Items.Add(new ComboBoxItem
                {
                    Content = _settings.DisplayName(tab) + (tab.Id == activeId ? " (Current)" : ""),
                    Tag = tab.Id
                });
            TargetProviderCombo.Items.Add(new ComboBoxItem { Content = "All other loaded AIs", Tag = "all" });

            string pick = toId == "all" || others.Any(t => t.Id == toId) ? toId! : (others.FirstOrDefault()?.Id ?? "all");
            SelectComboByTag(TargetProviderCombo, pick);
        }

        private void RefreshComboLabels()
        {
            if (!_uiReady || _updatingCombos) return;
            var enabled = EnabledTabs();
            if (enabled.Count == 0) return;
            _updatingCombos = true;
            FillSyncCombos(enabled, SelectedTag(SourceProviderCombo), SelectedTag(TargetProviderCombo));
            _updatingCombos = false;
            UpdateHints();
        }

        private void SyncSelection_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!_uiReady || _updatingCombos) return;
            if (ReferenceEquals(sender, SourceProviderCombo))
            {
                _updatingCombos = true;
                FillTargetCombo(EnabledTabs(), SelectedTag(TargetProviderCombo));
                _updatingCombos = false;
            }
            UpdateHints();
        }

        // ---------- Broadcast target pills ----------
        private void BuildBroadcastPills(List<AiTabProfile> enabledTabs)
        {
            _updatingPills = true;
            BroadcastPills.Children.Clear();
            var ids = _settings.BroadcastTabIds ??= enabledTabs.Take(3).Select(t => t.Id).ToList();
            ids.RemoveAll(i => !enabledTabs.Any(t => t.Id == i));
            foreach (var tab in enabledTabs)
            {
                var pill = new System.Windows.Controls.Primitives.ToggleButton
                {
                    Style = (Style)FindResource("PillToggleSmall"),
                    Content = _settings.DisplayName(tab),
                    Tag = tab.Id,
                    IsChecked = ids.Contains(tab.Id),
                    ToolTip = $"Tick to include {_settings.DisplayName(tab)} when you broadcast a prompt"
                };
                System.Windows.Automation.AutomationProperties.SetName(pill, $"Broadcast to {_settings.DisplayName(tab)}");
                pill.Checked += Pill_Changed;
                pill.Unchecked += Pill_Changed;
                BroadcastPills.Children.Add(pill);
            }
            _updatingPills = false;
        }

        private void SyncPillsToSettings()
        {
            _settings.BroadcastTabIds = BroadcastPills.Children
                .OfType<System.Windows.Controls.Primitives.ToggleButton>()
                .Where(b => b.IsChecked == true)
                .Select(b => b.Tag?.ToString() ?? "")
                .Where(i => i.Length > 0).ToList();
            SaveUserSettings();
            UpdateHints();
        }

        private void Pill_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingPills) return;
            SyncPillsToSettings();
        }

        private List<AiTabProfile> BroadcastTargets()
        {
            var ids = _settings.BroadcastTabIds ?? new List<string>();
            return _settings.Tabs.Where(t => t.Enabled && ids.Contains(t.Id)).ToList();
        }

        // ---------- Broadcast bar show / hide ----------
        private void ApplyBroadcastBar()
        {
            BroadcastBar.Visibility = _settings.ShowBroadcastBar ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetBroadcastBarVisible(bool visible)
        {
            _settings.ShowBroadcastBar = visible;
            SaveUserSettings();
            ApplyBroadcastBar();
            StatusText.Text = visible
                ? "Broadcast bar shown."
                : "Broadcast bar hidden. Press Ctrl+B or use the ☰ menu to show it again.";
            if (visible) PromptBox.Focus();
        }

        private void ToggleBroadcastBar() => SetBroadcastBarVisible(!_settings.ShowBroadcastBar);
        private void HideBroadcastButton_Click(object sender, RoutedEventArgs e) => SetBroadcastBarVisible(false);

        private void BroadcastPills_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is ScrollViewer sv)
            {
                sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta);
                e.Handled = true;
            }
        }

        // ---------- Hamburger menu ----------
        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            MainMenu.PlacementTarget = MenuButton;
            MainMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            MainMenu.IsOpen = true;
        }

        private void MenuNewTab_Click(object sender, RoutedEventArgs e) => ShowAddAi();
        private void MenuSyncLog_Click(object sender, RoutedEventArgs e) => SyncLogButton_Click(sender, e);
        private void DevCredit_Click(object sender, MouseButtonEventArgs e) => AppLinks.Open(AppLinks.Website);


        // ---------- Layout: compact mode and responsive top bar ----------
        private bool _twoRows;

        private void ApplyLayoutMetrics()
        {
            bool compact = IsCompact;
            double h = compact ? 24 : 28;
            foreach (var b in new System.Windows.Controls.Button[] { MenuButton, TabsLeftArrow, TabsRightArrow, QuickAddAiButton, SwapButton, SyncNowButton, ReloadTabButton, SleepTabButton, SplitViewButton, SynthesizeButton })
                b.Height = h;
            foreach (var c in new System.Windows.Controls.ComboBox[] { SourceProviderCombo, TargetProviderCombo, SyncModeCombo, WrapperCombo })
                { c.MinHeight = 0; c.Height = h; }
            RightHalf.ItemHeight = h + 2;
            DevBarBorder.Padding = compact ? new Thickness(12, 3, 12, 3) : new Thickness(14, 6, 14, 6);
            TopBar.Padding = compact ? new Thickness(5, 3, 5, 3) : new Thickness(6, 4, 6, 4);
            TitleBar.Height = compact ? 28 : 32;
            foreach (var item in ProviderTabs.Items.OfType<TabItem>()) item.Height = h;
            ApplyResponsiveLayout();
        }

        private void TopBar_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.WidthChanged) ApplyResponsiveLayout();
        }

        /// <summary>Narrow windows: shorter labels and smaller drop-downs; still too narrow: the Sync tools drop to a second row under the tabs.</summary>
        private void ApplyResponsiveLayout()
        {
            if (TopBar == null || RightHalf == null || TopBar.ActualWidth < 100) return;
            bool compact = IsCompact;
            double inner = (TopBar.ActualWidth - 14) / ThemeManager.UiScale;

            bool small = compact || inner < 1060;
            var labelVis = small ? Visibility.Collapsed : Visibility.Visible;
            SyncFromLabel.Visibility = labelVis;
            SyncToLabel.Visibility = labelVis;
            SourceProviderCombo.Width = TargetProviderCombo.Width = small ? (compact ? 100 : 108) : 128;
            SyncModeCombo.Width = small ? (compact ? 92 : 98) : 104;
            WrapperCombo.Width = small ? (compact ? 108 : 116) : 136;
            SyncToLabel.Margin = new Thickness(0);
            SourceProviderCombo.Margin = new Thickness(0, 0, small ? 6 : 0, 0);
            DevSite.Visibility = TopBar.ActualWidth < 820 ? Visibility.Collapsed : Visibility.Visible;

            RightHalf.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
            double rightNeeded = RightHalf.DesiredSize.Width + 10;
            double leftMin = compact ? 230 : 340;
            bool twoRows = inner < rightNeeded + leftMin;
            SyncToLabel.Margin = small ? new Thickness(0) : new Thickness(8, 0, 6, 0);
            if (twoRows == _twoRows && TopBarGrid.RowDefinitions.Count > 0 && (Grid.GetRow(RightHalf) == (twoRows ? 1 : 0))) return;
            _twoRows = twoRows;
            if (twoRows)
            {
                Grid.SetColumnSpan(LeftHalf, 2);
                Grid.SetRow(RightHalf, 1);
                Grid.SetColumn(RightHalf, 0);
                Grid.SetColumnSpan(RightHalf, 2);
                RightHalf.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
                RightHalf.Margin = new Thickness(0, 5, 0, 0);
            }
            else
            {
                Grid.SetColumnSpan(LeftHalf, 1);
                Grid.SetRow(RightHalf, 0);
                Grid.SetColumn(RightHalf, 1);
                Grid.SetColumnSpan(RightHalf, 1);
                RightHalf.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
                RightHalf.Margin = new Thickness(10, 0, 0, 0);
            }
        }

        // ---------- Tab strip arrows: tabs always show whole (never half a tab), the arrows move one tab at a time ----------
        private int _firstTab;
        private int _visibleTabs;
        private bool _tabArrowsQueued;

        private void QueueTabArrows()
        {
            if (_tabArrowsQueued) return;
            _tabArrowsQueued = true;
            _ = Dispatcher.BeginInvoke(new Action(() => { _tabArrowsQueued = false; UpdateTabArrows(); }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private double TabsAvailableWidth() =>
            LeftHalf.ActualWidth
            - (MenuButton.ActualWidth + MenuButton.Margin.Left + MenuButton.Margin.Right)
            - (QuickAddAiButton.ActualWidth + QuickAddAiButton.Margin.Left + QuickAddAiButton.Margin.Right);

        private List<double> TabWidths() => ProviderTabs.Items.OfType<TabItem>().Select(t => t.ActualWidth).ToList();

        /// <summary>How many whole tabs, starting at 'first', fit into 'max' pixels (at least one).</summary>
        private static int FitCount(List<double> w, int first, double max, out double sum)
        {
            sum = 0;
            int c = 0;
            for (int i = first; i < w.Count; i++)
            {
                if (sum + w[i] > max + 0.5) break;
                sum += w[i];
                c++;
            }
            if (c == 0 && first < w.Count) { c = 1; sum = Math.Min(w[first], max); }
            return c;
        }

        private void UpdateTabArrows()
        {
            if (LeftHalf == null || !IsLoaded) return;
            var w = TabWidths();
            int n = w.Count;
            if (n == 0 || w.Any(x => x <= 0)) return;       // not measured yet
            double avail = TabsAvailableWidth();
            if (avail < 60) return;

            if (w.Sum() <= avail + 0.5)
            {
                _firstTab = 0;
                _visibleTabs = n;
                TabsLeftArrow.Visibility = TabsRightArrow.Visibility = Visibility.Collapsed;
                TabsScroll.ClearValue(WidthProperty);
                TabsScroll.ScrollToHorizontalOffset(0);
                return;
            }

            TabsLeftArrow.Visibility = TabsRightArrow.Visibility = Visibility.Visible;
            double max = Math.Max(40, avail - 54);          // room for the two arrows
            _firstTab = Math.Clamp(_firstTab, 0, n - 1);
            int c = FitCount(w, _firstTab, max, out double sum);
            while (_firstTab > 0 && _firstTab + c >= n && sum + w[_firstTab - 1] <= max + 0.5)
            {
                _firstTab--;                                  // at the end: pull earlier tabs in instead of leaving a gap
                c = FitCount(w, _firstTab, max, out sum);
            }
            TabsScroll.Width = sum;
            TabsScroll.UpdateLayout();
            TabsScroll.ScrollToHorizontalOffset(w.Take(_firstTab).Sum());
            _visibleTabs = c;
            TabsLeftArrow.IsEnabled = _firstTab > 0;
            TabsRightArrow.IsEnabled = _firstTab + c < n;
        }

        private void EnsureSelectedTabVisible()
        {
            int idx = ProviderTabs.SelectedIndex;
            var w = TabWidths();
            if (idx < 0 || w.Count == 0 || w.Any(x => x <= 0)) return;
            double max = Math.Max(40, TabsAvailableWidth() - 54);
            if (idx < _firstTab) _firstTab = idx;
            else while (_firstTab < idx && _firstTab + FitCount(w, _firstTab, max, out _) <= idx) _firstTab++;
            UpdateTabArrows();
        }

        private void StepTabs(int direction)
        {
            int n = ProviderTabs.Items.Count;
            if (direction < 0 && _firstTab > 0) _firstTab--;
            else if (direction > 0 && _firstTab + _visibleTabs < n) _firstTab++;
            UpdateTabArrows();
        }

        private void LeftHalf_SizeChanged(object sender, SizeChangedEventArgs e) => QueueTabArrows();
        private void ProviderTabs_SizeChanged(object sender, SizeChangedEventArgs e) => QueueTabArrows();
        private void TabsLeftArrow_Click(object sender, RoutedEventArgs e) => StepTabs(-1);
        private void TabsRightArrow_Click(object sender, RoutedEventArgs e) => StepTabs(1);
        private void TabsScroll_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (TabsLeftArrow.Visibility != Visibility.Visible) return;
            StepTabs(e.Delta > 0 ? -1 : 1);
            e.Handled = true;
        }

        private void MenuReopen_Click(object sender, RoutedEventArgs e) => ReopenClosedTab();
        private void MenuSynthesize_Click(object sender, RoutedEventArgs e) => _ = SynthesizeAsync();
        private void SynthesizeButton_Click(object sender, RoutedEventArgs e) => _ = SynthesizeAsync();
        private void MenuExport_Click(object sender, RoutedEventArgs e)
        {
            if (ActiveTabId is string id) _ = ExportChatAsync(id);
        }
        private void MenuSplit_Click(object sender, RoutedEventArgs e) => SplitViewButton_Click(sender, e);
        private void MenuBroadcastBar_Click(object sender, RoutedEventArgs e) => ToggleBroadcastBar();
        private void MenuSettings_Click(object sender, RoutedEventArgs e) => OpenSettings(false);
        private void MenuDocs_Click(object sender, RoutedEventArgs e) => new DocsWindow { Owner = this }.ShowDialog();
        private void MenuAbout_Click(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();

        // ---------- Keyboard shortcuts ----------
        // Ctrl+B bar, Ctrl+T new AI tab, Ctrl+Shift+S split view, Ctrl+1..9 pick tab, Ctrl+Tab / Ctrl+Shift+Tab next/previous tab.
        private Action? ShortcutFor(Key key, ModifierKeys mods)
        {
            bool ctrl = (mods & ModifierKeys.Control) != 0;
            bool shift = (mods & ModifierKeys.Shift) != 0;
            bool alt = (mods & ModifierKeys.Alt) != 0;
            if (!ctrl || alt) return null;

            if (key == Key.B && !shift) return ToggleBroadcastBar;
            if (key == Key.T && !shift) return () => OpenSettings(true);
            if (key == Key.T && shift) return ReopenClosedTab;
            if (key == Key.S && shift) return () => SplitViewButton_Click(this, new RoutedEventArgs());
            if (key == Key.Tab) { int dir = shift ? -1 : 1; return () => CycleTab(dir); }
            if (!shift)
            {
                int n = key >= Key.D1 && key <= Key.D9 ? key - Key.D1
                      : key >= Key.NumPad1 && key <= Key.NumPad9 ? key - Key.NumPad1 : -1;
                if (n >= 0) return () => SelectTabByIndex(n);
            }
            return null;
        }

        private void SelectTabByIndex(int index)
        {
            if (index >= 0 && index < ProviderTabs.Items.Count) ProviderTabs.SelectedIndex = index;
        }

        private void CycleTab(int direction)
        {
            int n = ProviderTabs.Items.Count;
            if (n < 2) return;
            ProviderTabs.SelectedIndex = (ProviderTabs.SelectedIndex + direction + n) % n;
        }

        private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            var action = ShortcutFor(key, Keyboard.Modifiers);
            if (action == null) return;
            e.Handled = true;
            Dispatcher.BeginInvoke(action);
        }

        // Keys pressed while an AI web page has focus never reach WPF, so a tiny script in every page reports our
        // shortcut keys back to the app (and stops the page from also reacting to them).
        private const string ShortcutScript = @"
(function () {
  if (window.__omniKeys) return; window.__omniKeys = true;
  window.addEventListener('keydown', function (e) {
    if (!e.ctrlKey || e.altKey || e.metaKey) return;
    var c = e.code, hit = false;
    if (!e.shiftKey && (c === 'KeyB' || c === 'KeyT' || /^(Digit|Numpad)[1-9]$/.test(c))) hit = true;
    if (e.shiftKey && (c === 'KeyS' || c === 'KeyT')) hit = true;
    if (c === 'Tab') hit = true;
    if (!hit) return;
    e.preventDefault(); e.stopPropagation();
    try { window.chrome.webview.postMessage('omni:' + c + ':' + (e.shiftKey ? '1' : '0')); } catch (x) { }
  }, true);
})();";

        private async Task InstallShortcutBridgeAsync(WebView2 view)
        {
            try
            {
                await view.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(ShortcutScript);
                view.CoreWebView2.NewWindowRequested += (_, a) =>
                {
                    try
                    {
                        var uri = new Uri(a.Uri);
                        if (uri.Scheme != "http" && uri.Scheme != "https") return;
                        string host = uri.Host.ToLowerInvariant();
                        // Sign-in popups must stay inside the app (they hand the login back to the tab).
                        string[] signIn = { "accounts.google.", "login.microsoftonline.", "login.live.", "appleid.apple.", "auth0.com", "okta.com" };
                        if (signIn.Any(h => host.Contains(h))) return;
                        // GitHub: only its login/OAuth pages stay in-app; every other GitHub link opens in the normal browser.
                        if (host == "github.com" && (uri.AbsolutePath.StartsWith("/login") || uri.AbsolutePath.StartsWith("/sessions"))) return;
                        a.Handled = true;
                        string cur = "";
                        try { cur = new Uri(view.CoreWebView2.Source).Host.ToLowerInvariant(); } catch { }
                        if (cur != "" && host == cur) view.CoreWebView2.Navigate(a.Uri);   // same site: stay in this tab
                        else AppLinks.Open(a.Uri);                                          // other sites: your normal browser (already logged in)
                    }
                    catch { }
                };
                view.CoreWebView2.WebMessageReceived += (_, a) =>
                {
                    string? msg = null;
                    try { msg = a.TryGetWebMessageAsString(); } catch { }
                    if (msg == null || !msg.StartsWith("omni:", StringComparison.Ordinal)) return;
                    var parts = msg.Split(':');
                    if (parts.Length < 3) return;
                    var action = ShortcutFor(KeyFromCode(parts[1]), ModifierKeys.Control | (parts[2] == "1" ? ModifierKeys.Shift : ModifierKeys.None));
                    if (action != null) Dispatcher.BeginInvoke(action);
                };
            }
            catch { }
        }

        private static Key KeyFromCode(string code)
        {
            if (code == "KeyB") return Key.B;
            if (code == "KeyT") return Key.T;
            if (code == "KeyS") return Key.S;
            if (code == "Tab") return Key.Tab;
            if (code.Length == 6 && code.StartsWith("Digit") && char.IsDigit(code[5])) return Key.D0 + (code[5] - '0');
            if (code.Length == 7 && code.StartsWith("Numpad") && char.IsDigit(code[6])) return Key.NumPad0 + (code[6] - '0');
            return Key.None;
        }

        // ---------- Prompt box ----------
        private void PromptBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (PromptPlaceholder == null) return;
            PromptPlaceholder.Visibility = string.IsNullOrEmpty(PromptBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            UpdateHints();
        }

        private void PromptBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                e.Handled = true;
                SendButton_Click(SendButton, new RoutedEventArgs());
            }
        }

        // ---------- Live hints next to the two action buttons ----------
        private static string JoinNames(IEnumerable<string> names)
        {
            var list = names.ToList();
            return list.Count <= 4 ? string.Join(", ", list) : string.Join(", ", list.Take(3)) + $" +{list.Count - 3} more";
        }

        private void UpdateHints()
        {
            if (!_uiReady) return;

            var targets = BroadcastTargets();
            bool hasText = !string.IsNullOrWhiteSpace(PromptBox.Text);
            if (targets.Count == 0)
                SendButton.ToolTip = "Tick at least one AI above first.";
            else
            {
                string who = JoinNames(targets.Select(t => _settings.DisplayName(t)));
                SendButton.ToolTip = hasText
                    ? $"Ready - will send to {targets.Count} AI{(targets.Count == 1 ? "" : "s")}: {who}"
                    : $"Type a prompt above. It will go to {targets.Count} AI{(targets.Count == 1 ? "" : "s")}: {who}";
            }

            var src = _settings.Tabs.FirstOrDefault(t => t.Id == SelectedTag(SourceProviderCombo));
            string? dstTag = SelectedTag(TargetProviderCombo);
            var dst = _settings.Tabs.FirstOrDefault(t => t.Id == dstTag);
            string modeTag = SelectedTag(SyncModeCombo) ?? "last";
            string what = modeTag == "code" ? "last code block / file" : modeTag == "page" ? "selected text or page text" : modeTag == "last" ? "last reply" : "last 8 messages";
            if (src == null)
                SyncNowButton.ToolTip = "Pick which AI to copy from.";
            else if (dstTag == "all")
                SyncNowButton.ToolTip = $"Ready - will copy {_settings.DisplayName(src)}'s {what} into every other loaded AI";
            else if (dst == null)
                SyncNowButton.ToolTip = "Add a second AI tab to relay replies between AIs.";
            else
                SyncNowButton.ToolTip = $"Ready - will copy {_settings.DisplayName(src)}'s {what} into {_settings.DisplayName(dst)}" +
                                (_settings.AutoSendOnSync ? "" : " (you press Send there)");
        }

        private void BroadcastSay(string message) { StatusText.Text = message; }
        private void SyncSay(string message) { StatusText.Text = message; }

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

        // One shared load task per tab: a second caller (Sync, Broadcast, a click) waits for the same load
        // instead of seeing the tab as "loaded" while its page is still opening.
        private readonly Dictionary<string, Task> _loadTasks = new(StringComparer.OrdinalIgnoreCase);

        private Task EnsureTabLoadedAsync(AiTabProfile profile)
        {
            if (!_webViews.ContainsKey(profile.Id)) return Task.CompletedTask;
            if (_initializedIds.Contains(profile.Id))
                return _loadTasks.TryGetValue(profile.Id, out var running) ? running : Task.CompletedTask;
            var task = LoadTabCoreAsync(profile);
            _loadTasks[profile.Id] = task;
            return task;
        }

        /// <summary>Opens one tab in its own WebView2 profile folder (Profiles\&lt;id&gt;), so every account stays separate.</summary>
        private async Task LoadTabCoreAsync(AiTabProfile profile)
        {
            if (!_webViews.TryGetValue(profile.Id, out var view))
                return;

            _initializedIds.Add(profile.Id);
            try
            {
                string profilePath = Path.Combine(AppDataDir, "Profiles", profile.Id);
                Directory.CreateDirectory(profilePath);
                var env = await CoreWebView2Environment.CreateAsync(userDataFolder: profilePath);
                await view.EnsureCoreWebView2Async(env);
                await InstallShortcutBridgeAsync(view);

                view.CoreWebView2.SourceChanged += (_, _) =>
                {
                    string current = view.CoreWebView2.Source;
                    if (!string.IsNullOrWhiteSpace(current) && current.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    {
                        profile.LastUrl = current;
                        SaveUserSettings();
                    }
                };

                string tabId = profile.Id;
                view.CoreWebView2.NavigationCompleted += (_, _) => ApplyTabLook(tabId);
                var loadingView = view;
                view.CoreWebView2.FaviconChanged += async (_, _) => await SaveFaviconAsync(tabId, loadingView);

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
                _loadTasks.Remove(profile.Id);
                StatusText.Text = $"Failed loading {profile.Name}: {ex.Message}";
            }
            UpdateTabIndicators();
        }

        private async void ProviderTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProviderTabs.SelectedItem is TabItem tab && tab.Tag is string id)
            {
                _ = Dispatcher.BeginInvoke(new Action(EnsureSelectedTabVisible), System.Windows.Threading.DispatcherPriority.Loaded);
                var profile = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (profile != null)
                {
                    RefreshPaneVisibility();
                    RefreshComboLabels();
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
                _loadTasks.Remove(id);

                var fresh = new WebView2 { Visibility = Visibility.Visible };
                _webViews[id] = fresh;
                WebViewHostGrid.Children.Add(fresh);
                UpdateTabIndicators();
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
            var dlg = new SettingsWindow(_settings, openProvidersTab, ClearSessionAsync, OpenDevToolsAsync, ClearCacheAsync) { Owner = this };
            if (dlg.ShowDialog() == true)
            {
                _settings = dlg.ResultSettings;
                SaveUserSettings();
                RebuildTabsAndDropdowns();
                ThemeManager.Apply(_settings.ThemeName, _settings.AccentName, _settings.UiScalePercent);
                ApplyLayoutMetrics();
                ApplyUiScale();
                ApplyBroadcastBar();
                ApplyAllTabLooks();
                string? hkErr = ApplyGlobalHotkey();
                StatusText.Text = hkErr ?? "Settings & AI tabs updated.";
            }
        }

        private void QuickAddAiButton_Click(object sender, RoutedEventArgs e) => ShowAddAi();

        /// <summary>The ＋ button: pick AIs from the big list (or any web address); each becomes a tab with its own login.</summary>
        private void ShowAddAi()
        {
            var dlg = new AddAiWindow(_settings.Tabs) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.Result.Count == 0) return;
            foreach (var t in dlg.Result) _settings.Tabs.Add(t);
            SaveUserSettings();
            RebuildTabsAndDropdowns();
            ApplyLayoutMetrics();
            SelectTabById(dlg.Result[0].Id);
            StatusText.Text = dlg.Result.Count == 1
                ? $"Added {dlg.Result[0].Name}. Sign in inside the tab - it stays signed in."
                : $"Added {dlg.Result.Count} AIs. Open each tab and sign in once - they stay signed in.";
        }

        // ---------- Text / interface size (top bar, broadcast bar, bottom bar; AI pages keep their own size) ----------
        private void ApplyUiScale()
        {
            double s = ThemeManager.UiScale;
            var t = Math.Abs(s - 1.0) < 0.001 ? null : new System.Windows.Media.ScaleTransform(s, s);
            TopBarGrid.LayoutTransform = (System.Windows.Media.Transform?)t ?? System.Windows.Media.Transform.Identity;
            if (BroadcastBar.Child is FrameworkElement bc) bc.LayoutTransform = (System.Windows.Media.Transform?)t ?? System.Windows.Media.Transform.Identity;
            DevBarBorder.LayoutTransform = (System.Windows.Media.Transform?)t ?? System.Windows.Media.Transform.Identity;
            ApplyResponsiveLayout();
        }

        private void SwapButton_Click(object sender, RoutedEventArgs e)
        {
            string? srcId = SelectedTag(SourceProviderCombo);
            string? dstId = SelectedTag(TargetProviderCombo);
            if (string.IsNullOrWhiteSpace(srcId) || string.IsNullOrWhiteSpace(dstId) || dstId == "all")
            {
                SyncSay("Pick one specific AI in 'Paste into' to swap.");
                return;
            }
            _updatingCombos = true;
            SelectComboByTag(SourceProviderCombo, dstId);
            FillTargetCombo(EnabledTabs(), srcId);
            _updatingCombos = false;
            UpdateHints();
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

        private void SyncLogButton_Click(object sender, RoutedEventArgs e)
        {
            var res = System.Windows.MessageBox.Show(
                _lastSyncLog + "\n\nCopy last synced text to clipboard?",
                "SyncMind - Last Sync Log",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);
            if (res == MessageBoxResult.Yes && !string.IsNullOrWhiteSpace(_lastSyncLog))
            {
                try { System.Windows.Clipboard.SetText(_lastSyncLog); } catch { }
            }
        }

        // ---------- Window buttons (the top bar is the title bar) ----------
        private void CaptionMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void CaptionMax_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void CaptionClose_Click(object sender, RoutedEventArgs e) => Close();

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Only empty bar space drags the window; buttons, tabs and drop-downs keep their own clicks
            for (var d = e.OriginalSource as DependencyObject; d != null && d != TitleBar; d = (d is System.Windows.Media.Visual || d is System.Windows.Media.Media3D.Visual3D) ? System.Windows.Media.VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
                if (d is System.Windows.Controls.Primitives.ButtonBase || d is TabItem || d is System.Windows.Controls.ComboBox || d is System.Windows.Controls.Primitives.ScrollBar) return;
            if (e.ClickCount == 2) { CaptionMax_Click(sender, e); return; }
            if (e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); } catch { } }
        }

        /// <summary>Maximize glyph/tooltip follow the window state; a maximized borderless window overhangs the screen edge, so pad it back in.</summary>
        private void UpdateCaptionState()
        {
            bool max = WindowState == WindowState.Maximized;
            CaptionMaxButton.Content = max ? "\uE923" : "\uE922";
            CaptionMaxButton.ToolTip = max ? "Restore" : "Maximize";
            RootLayout.Margin = max ? MaximizedOverhang() : new Thickness(0);
        }

        [DllImport("user32.dll")] private static extern int GetSystemMetricsForDpi(int nIndex, uint dpi);

        /// <summary>Size of the invisible frame a maximized borderless window hangs over the screen, for the monitor it is on.</summary>
        private Thickness MaximizedOverhang()
        {
            try
            {
                var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
                uint d = (uint)Math.Round(dpi.PixelsPerInchX);
                int pad = GetSystemMetricsForDpi(92, d);            // SM_CXPADDEDBORDER
                double x = (GetSystemMetricsForDpi(32, d) + pad) / dpi.DpiScaleX;   // SM_CXSIZEFRAME
                double y = (GetSystemMetricsForDpi(33, d) + pad) / dpi.DpiScaleY;   // SM_CYSIZEFRAME
                return new Thickness(x, y, x, y);
            }
            catch
            {
                var t = SystemParameters.WindowResizeBorderThickness;
                return new Thickness(t.Left, t.Top, t.Right, t.Bottom);
            }
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            UpdateCaptionState();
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
            string? srcId = SelectedTag(SourceProviderCombo);
            string? dstChoice = SelectedTag(TargetProviderCombo);
            string modeTag = SelectedTag(SyncModeCombo) ?? "last";
            bool codeMode = modeTag == "code";
            bool pageMode = modeTag == "page";
            bool lastReplyOnly = modeTag != "context";

            var srcProfile = _settings.Tabs.FirstOrDefault(t => t.Id == srcId);
            if (srcProfile == null || !_webViews.TryGetValue(srcProfile.Id, out var srcView))
            {
                SyncSay("Pick an AI in 'Copy from' first.");
                return;
            }

            string srcName = _settings.DisplayName(srcProfile);
            await EnsureTabLoadedAsync(srcProfile);

            var targets = dstChoice == "all"
                ? _settings.Tabs.Where(t => t.Enabled && t.Id != srcProfile.Id).ToList()
                : _settings.Tabs.Where(t => t.Id == dstChoice && t.Id != srcProfile.Id).ToList();

            if (targets.Count == 0)
            {
                SyncSay($"Pick a different AI in 'Paste into' than {srcName}.");
                return;
            }

            SyncSay($"Reading from {srcName}...");
            string transcript = codeMode
                ? await WebViewBridge.ExtractLastBlockAsync(srcView, _settings.MaxSyncChars)
                : pageMode
                ? await WebViewBridge.ExtractPageAsync(srcView, _settings.MaxSyncChars)
                : await WebViewBridge.ExtractTranscriptAsync(
                    srcView, srcProfile.ProviderType, srcProfile.Name, lastReplyOnly, _settings.MaxSyncChars,
                    DefaultProviders.ReplySelectorIsCustom(srcProfile) ? srcProfile.LastMessageSelector : null);

            if (string.IsNullOrWhiteSpace(transcript))
            {
                SyncSay(pageMode ? $"No text found on the {srcName} page."
                                 : codeMode ? $"No code block or file found in {srcName}. Use 'Last reply' instead."
                                 : $"No messages found in {srcName} tab yet.");
                return;
            }
            bool hasFiles = await WebViewBridge.HasFilesOrImagesAsync(srcView);

            string pairKey = $"{srcProfile.Id}->{string.Join(",", targets.Select(t => t.Id))}:{modeTag}";
            if (_lastSyncedByPair.TryGetValue(pairKey, out var prev) && prev == transcript)
            {
                if (!_warnedDuplicatePairs.Contains(pairKey))
                {
                    _warnedDuplicatePairs.Add(pairKey);
                    SyncSay($"{srcName} unchanged — click Sync Reply Now again to force resend.");
                    return;
                }
            }
            _warnedDuplicatePairs.Remove(pairKey);

            var sb = new StringBuilder();
            sb.AppendLine($"[Synced from {srcName}]");
            sb.AppendLine(transcript);
            string syncPacket = WrapSyncPacket(sb.ToString().Trim());
            _lastSyncLog = syncPacket;

            if (_settings.AutoSwitchTabOnSync)
                SelectTabById(targets[0].Id);

            var results = new List<string>();
            foreach (var target in targets)
            {
                await EnsureTabLoadedAsync(target);
                SyncSay($"Sending {srcName} -> {_settings.DisplayName(target)}...");
                string res = await WebViewBridge.InjectAndSendAsync(
                    _webViews[target.Id], target.Name, syncPacket, target.InputSelector, target.SendButtonSelector, _settings.AutoSendOnSync);
                results.Add(res);
                await Task.Delay(250);
            }

            _lastSyncedByPair[pairKey] = transcript;
            Stores.AddHistory(new HistoryEntry
            {
                Mode = "Sync", From = srcName, Text = syncPacket,
                ToIds = targets.Select(t => t.Id).ToList(),
                ToNames = targets.Select(t => _settings.DisplayName(t)).ToList()
            });
            SyncSay($"Synced [{srcName}] -> {string.Join(" | ", results)}" + (hasFiles ? "  NOTE: images/files in the reply are not copied (text only)." : ""));
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string prompt = PromptBox.Text.Trim();
            if (string.IsNullOrEmpty(prompt))
            {
                BroadcastSay("Type a prompt in the box first.");
                PromptBox.Focus();
                return;
            }
            var targets = BroadcastTargets();
            if (targets.Count == 0)
            {
                BroadcastSay("Tick at least one AI first.");
                return;
            }
            await SendTextToTabsAsync(prompt, targets, "Broadcast", "You");
        }

        /// <summary>Types text into each target tab and sends it; logs it to History.</summary>
        private async Task SendTextToTabsAsync(string text, List<AiTabProfile> targets, string mode, string from)
        {
            SendButton.IsEnabled = false;
            var results = new List<string>();
            try
            {
                int i = 0;
                foreach (var tab in targets)
                {
                    i++;
                    string name = _settings.DisplayName(tab);
                    BroadcastSay($"Sending to {name} ({i}/{targets.Count})...");
                    try
                    {
                        await EnsureTabLoadedAsync(tab);
                        string r = await WebViewBridge.InjectAndSendAsync(
                            _webViews[tab.Id], tab.Name, text, tab.InputSelector, tab.SendButtonSelector, true);
                        results.Add(r);
                    }
                    catch (Exception ex)
                    {
                        results.Add($"{name}: failed ({ex.Message})");
                    }
                }
                Stores.AddHistory(new HistoryEntry
                {
                    Mode = mode, From = from, Text = text,
                    ToIds = targets.Select(t => t.Id).ToList(),
                    ToNames = targets.Select(t => _settings.DisplayName(t)).ToList()
                });
                BroadcastSay(string.Join(" | ", results));
            }
            finally
            {
                SendButton.IsEnabled = true;
            }
        }

        // ---------- Per-tab actions (tab right-click menu and Settings) ----------
        private System.Windows.Controls.ContextMenu BuildTabMenu(string id)
        {
            var menu = new System.Windows.Controls.ContextMenu();
            void Add(string header, Action act)
            {
                var mi = new System.Windows.Controls.MenuItem { Header = header };
                mi.Click += (_, _) => act();
                menu.Items.Add(mi);
            }
            Add("↻  Reload", () => { SelectTabById(id); ReloadTabButton_Click(this, new RoutedEventArgs()); });
            Add("🛠  Open DevTools", async () => StatusText.Text = await OpenDevToolsAsync(id));
            Add("🧹  Clear session / cookies (log out)", async () =>
            {
                var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (p == null) return;
                if (System.Windows.MessageBox.Show(this,
                        $"Log out of {_settings.DisplayName(p)} and delete this tab's cookies and saved site data?\n\nOther tabs are not affected.",
                        "Clear session", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                StatusText.Text = await ClearSessionAsync(id);
            });
            menu.Items.Add(new System.Windows.Controls.Separator());
            Add("🗑  Clear cache (keep login)", async () => StatusText.Text = await ClearCacheAsync(id));
            Add("📝  Export chat (.md)", () => _ = ExportChatAsync(id));
            menu.Items.Add(new System.Windows.Controls.Separator());
            Add("✕  Hide tab", () => HideTab(id));
            Add("↩  Reopen closed tab   (Ctrl+Shift+T)", ReopenClosedTab);
            return menu;
        }

        /// <summary>Opens the browser developer tools for a tab (loads it first if needed).</summary>
        public async Task<string> OpenDevToolsAsync(string id)
        {
            var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
            if (p == null || !_webViews.ContainsKey(id)) return "Save the settings first, then open DevTools for this tab.";
            try
            {
                await EnsureTabLoadedAsync(p);
                _webViews[id].CoreWebView2?.OpenDevToolsWindow();
                return $"Opened DevTools for {_settings.DisplayName(p)}.";
            }
            catch (Exception ex) { return $"Could not open DevTools: {ex.Message}"; }
        }

        /// <summary>Deletes one tab's cookies and site data (its own profile only) so another account can sign in.</summary>
        public async Task<string> ClearSessionAsync(string id)
        {
            var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
            string name = p != null ? _settings.DisplayName(p) : "this tab";
            try
            {
                if (_initializedIds.Contains(id) && _webViews.TryGetValue(id, out var view) && view.CoreWebView2 != null)
                {
                    await view.CoreWebView2.Profile.ClearBrowsingDataAsync();
                    if (p != null)
                    {
                        p.LastUrl = "";
                        SaveUserSettings();
                        view.CoreWebView2.Navigate(p.Url);
                    }
                    return $"Cleared the session for {name}. You can now sign in with another account.";
                }
                string folder = Path.Combine(AppDataDir, "Profiles", id);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (p != null) { p.LastUrl = ""; SaveUserSettings(); }
                return $"Cleared the session for {name}.";
            }
            catch (Exception ex) { return $"Could not clear {name}: {ex.Message}"; }
        }


        /// <summary>Deletes only the browser cache of one tab. Cookies and logins stay, so nobody is logged out.</summary>
        public async Task<string> ClearCacheAsync(string id)
        {
            var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
            string name = p != null ? _settings.DisplayName(p) : "this tab";
            try
            {
                if (p == null || !_webViews.ContainsKey(id)) return "Save the settings first.";
                await EnsureTabLoadedAsync(p);
                var core = _webViews[id].CoreWebView2;
                if (core == null) return $"{name} is not ready yet.";
                await core.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache | CoreWebView2BrowsingDataKinds.CacheStorage);
                return $"Cleared the cache for {name}. You stay logged in.";
            }
            catch (Exception ex) { return $"Could not clear the cache for {name}: {ex.Message}"; }
        }

        /// <summary>Saves the recent messages of a tab as a Markdown file (the page only exposes the latest turns).</summary>
        private async Task ExportChatAsync(string id)
        {
            var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
            if (p == null || !_webViews.TryGetValue(id, out var view)) return;
            try
            {
                await EnsureTabLoadedAsync(p);
                StatusText.Text = $"Reading {_settings.DisplayName(p)}...";
                string text = await WebViewBridge.ExtractTranscriptAsync(view, p.ProviderType, p.Name, false, 200000,
                    DefaultProviders.ReplySelectorIsCustom(p) ? p.LastMessageSelector : null);
                if (string.IsNullOrWhiteSpace(text)) { StatusText.Text = $"No messages found in {_settings.DisplayName(p)} yet."; return; }
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Markdown (*.md)|*.md",
                    FileName = $"{p.Name}-chat-{DateTime.Now:yyyy-MM-dd-HHmm}.md".Replace(' ', '-')
                };
                if (dlg.ShowDialog(this) != true) { StatusText.Text = "Export cancelled."; return; }
                string md = $"# {_settings.DisplayName(p)} chat\n\n_Exported from SyncMind on {DateTime.Now:yyyy-MM-dd HH:mm}. Contains the most recent messages the page shows._\n\n{text}\n";
                File.WriteAllText(dlg.FileName, md, new UTF8Encoding(false));
                StatusText.Text = $"Saved chat to {Path.GetFileName(dlg.FileName)}.";
            }
            catch (Exception ex) { StatusText.Text = $"Could not export: {ex.Message}"; }
        }

        // ---------- Per-tab zoom + custom CSS ----------
        private void ApplyTabLook(string id)
        {
            var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
            if (p == null || !_webViews.TryGetValue(id, out var view) || view.CoreWebView2 == null) return;
            try
            {
                int z = Math.Clamp(p.ZoomPercent <= 0 ? 100 : p.ZoomPercent, 80, 150);
                view.ZoomFactor = z / 100.0;
                string css = p.CustomCss ?? "";
                string js = "(function(){var s=document.getElementById('omni-custom-css');"
                          + (css.Trim().Length == 0
                              ? "if(s)s.remove();"
                              : "if(!s){s=document.createElement('style');s.id='omni-custom-css';(document.head||document.documentElement).appendChild(s);}s.textContent=" + JsonSerializer.Serialize(css) + ";")
                          + "})();";
                _ = view.CoreWebView2.ExecuteScriptAsync(js);
            }
            catch { }
        }

        private void ApplyAllTabLooks()
        {
            foreach (var id in _initializedIds.ToList()) ApplyTabLook(id);
        }

        // ---------- Sync wrappers ----------
        private void FillWrapperCombo()
        {
            string want = _settings.SyncWrapper ?? "raw";
            _updatingCombos = true;
            WrapperCombo.Items.Clear();
            void Add(string label, string tag) => WrapperCombo.Items.Add(new ComboBoxItem { Content = label, Tag = tag });
            Add("Raw (as is)", "raw");
            Add("Fact-Check & Critique", "factcheck");
            Add("Improve & Fix", "improve");
            Add("Summarize", "summarize");
            foreach (var pr in Stores.LoadPrompts().Where(x => x.Category.Equals("Wrapper", StringComparison.OrdinalIgnoreCase)))
                Add("★ " + pr.Title, "lib:" + pr.Id);
            SelectComboByTag(WrapperCombo, want);
            if (WrapperCombo.SelectedIndex < 0) WrapperCombo.SelectedIndex = 0;
            _updatingCombos = false;
        }

        private void WrapperCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_updatingCombos || !_uiReady) return;
            string tag = SelectedTag(WrapperCombo) ?? "raw";
            if (_settings.SyncWrapper == tag) return;
            _settings.SyncWrapper = tag;
            SaveUserSettings();
        }

        private string WrapSyncPacket(string packet)
        {
            string tag = _settings.SyncWrapper ?? "raw";
            string? template = tag switch
            {
                "factcheck" => "Please fact-check and critique the answer below, written by another AI. List anything wrong, unsupported or missing, then give a corrected answer.\n\n{{last_reply}}",
                "improve" => "Please improve and fix the answer below, written by another AI. Keep what is good, correct the mistakes and give me the better final version.\n\n{{last_reply}}",
                "summarize" => "Please summarize the answer below in a few short bullet points.\n\n{{last_reply}}",
                _ when tag.StartsWith("lib:") => Stores.LoadPrompts().FirstOrDefault(x => x.Id == tag[4..])?.Text,
                _ => null
            };
            if (string.IsNullOrWhiteSpace(template)) return packet;
            int i = template.IndexOf("{{last_reply}}", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return template.TrimEnd() + "\n\n" + packet;
            return (template[..i] + packet + template[(i + "{{last_reply}}".Length)..]).Trim();
        }

        // ---------- Global hotkey (works while another app is in front) ----------
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        private const int HotkeyId = 0x4F41;
        private const int WM_HOTKEY = 0x0312;
        private HwndSource? _hwndSource;
        private bool _hotkeyRegistered;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _hwndSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            _hwndSource?.AddHook(WndProc);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
            {
                handled = true;
                Dispatcher.BeginInvoke(RestoreAndFocusPrompt);
            }
            return IntPtr.Zero;
        }

        public static bool TryParseHotkey(string text, out uint mods, out uint vk)
        {
            mods = 0; vk = 0;
            foreach (var raw in (text ?? "").Split('+'))
            {
                string part = raw.Trim();
                if (part.Length == 0) return false;
                switch (part.ToLowerInvariant())
                {
                    case "ctrl": case "control": mods |= 0x2; break;
                    case "alt": mods |= 0x1; break;
                    case "shift": mods |= 0x4; break;
                    case "win": mods |= 0x8; break;
                    default:
                        if (!Enum.TryParse<Key>(part, true, out var k) || k == Key.None) return false;
                        vk = (uint)KeyInterop.VirtualKeyFromKey(k);
                        break;
                }
            }
            return mods != 0 && vk != 0;
        }

        /// <summary>(Re)registers the global hotkey from settings. Returns an error text, or null when fine.</summary>
        private string? ApplyGlobalHotkey()
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero) return null;
            if (_hotkeyRegistered) { UnregisterHotKey(handle, HotkeyId); _hotkeyRegistered = false; }
            if (!_settings.GlobalHotkeyEnabled) return null;
            if (!TryParseHotkey(_settings.GlobalHotkey, out uint mods, out uint vk))
                return $"The shortcut \"{_settings.GlobalHotkey}\" is not valid.";
            if (!RegisterHotKey(handle, HotkeyId, mods | 0x4000 /* no repeat */, vk))
                return $"Another app already uses {_settings.GlobalHotkey}. Pick a different global shortcut in Settings > General.";
            _hotkeyRegistered = true;
            return null;
        }

        /// <summary>Called by App when a second launch is attempted: show, restore and focus this window.</summary>
        public void BringToFront() => RestoreAndFocusPrompt();

        private void RestoreAndFocusPrompt()
        {
            _tray?.RestoreWindow();
            if (!_settings.ShowBroadcastBar) SetBroadcastBarVisible(true);
            Topmost = true; Topmost = false;   // makes Windows bring us to the front
            Activate();
            PromptBox.Focus();
            Keyboard.Focus(PromptBox);
        }


        // ---------- Synthesize best answer (user presses one button; one message goes to one Judge tab) ----------
        private async Task SynthesizeAsync()
        {
            if (_settings.Tabs.Count(t => t.Enabled) < 3)
            {
                StatusText.Text = "Synthesize needs at least three open AI tabs: two to compare and one Judge.";
                return;
            }
            var dlg = new SynthesizeWindow(_settings, ActiveTabId, _settings.AutoSendOnSync) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.JudgeId == null) return;
            var judge = _settings.Tabs.FirstOrDefault(t => t.Id == dlg.JudgeId);
            if (judge == null) return;

            var sb = new StringBuilder();
            sb.AppendLine(dlg.Instruction);
            var used = new List<string>();
            var missing = new List<string>();
            foreach (var id in dlg.SourceIds)
            {
                var p = _settings.Tabs.FirstOrDefault(t => t.Id == id);
                if (p == null || !_webViews.TryGetValue(id, out _)) continue;
                string name = _settings.DisplayName(p);
                StatusText.Text = $"Reading {name}...";
                await EnsureTabLoadedAsync(p);
                string reply = await WebViewBridge.ExtractTranscriptAsync(_webViews[id], p.ProviderType, p.Name, true, _settings.MaxSyncChars,
                    DefaultProviders.ReplySelectorIsCustom(p) ? p.LastMessageSelector : null);
                if (string.IsNullOrWhiteSpace(reply)) { missing.Add(name); continue; }
                used.Add(name);
                sb.AppendLine();
                sb.AppendLine($"=== Response {used.Count}: {name} ===");
                sb.AppendLine(reply.Trim());
            }

            if (used.Count < 2)
            {
                StatusText.Text = missing.Count > 0
                    ? $"Need replies from at least two AIs. No reply found in: {string.Join(", ", missing)}."
                    : "Need replies from at least two AIs.";
                return;
            }

            string packet = sb.ToString().Trim();
            _lastSyncLog = packet;
            SelectTabById(judge.Id);
            await EnsureTabLoadedAsync(judge);
            string judgeName = _settings.DisplayName(judge);
            StatusText.Text = $"Sending {used.Count} replies to {judgeName}...";
            string res = await WebViewBridge.InjectAndSendAsync(_webViews[judge.Id], judge.Name, packet, judge.InputSelector, judge.SendButtonSelector, dlg.AutoSend);
            Stores.AddHistory(new HistoryEntry
            {
                Mode = "Synthesize", From = string.Join(" + ", used), Text = packet,
                ToIds = new List<string> { judge.Id }, ToNames = new List<string> { judgeName }
            });
            StatusText.Text = $"Synthesize: {string.Join(" + ", used)} -> {res}" + (missing.Count > 0 ? $" (skipped, no reply: {string.Join(", ", missing)})" : "");
        }

        // ---------- Prompt Library ----------
        private async void OpenPromptLibrary()
        {
            var dlg = new PromptLibraryWindow { Owner = this };
            bool chosen = dlg.ShowDialog() == true;
            FillWrapperCombo();   // the library may have gained or lost "Wrapper" prompts
            if (!chosen || dlg.ChosenText == null) return;

            string text = dlg.ChosenText;
            if (text.Contains("{{last_reply}}", StringComparison.OrdinalIgnoreCase))
            {
                var src = _settings.Tabs.FirstOrDefault(t => t.Id == SelectedTag(SourceProviderCombo));
                if (src == null || !_webViews.TryGetValue(src.Id, out var srcView))
                {
                    StatusText.Text = "Pick an AI in 'Sync from' first - {{last_reply}} is taken from it.";
                    return;
                }
                await EnsureTabLoadedAsync(src);
                StatusText.Text = $"Reading the last reply from {_settings.DisplayName(src)}...";
                string reply = await WebViewBridge.ExtractTranscriptAsync(srcView, src.ProviderType, src.Name, true, _settings.MaxSyncChars,
                    DefaultProviders.ReplySelectorIsCustom(src) ? src.LastMessageSelector : null);
                if (string.IsNullOrWhiteSpace(reply))
                {
                    StatusText.Text = $"No reply found in {_settings.DisplayName(src)} to fill {{{{last_reply}}}}.";
                    return;
                }
                text = System.Text.RegularExpressions.Regex.Replace(text, @"\{\{last_reply\}\}", reply.Replace("$", "$$"),
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }

            if (dlg.BroadcastNow)
            {
                var targets = BroadcastTargets();
                if (targets.Count == 0)
                {
                    SetBroadcastBarVisible(true);
                    PromptBox.Text = text;
                    StatusText.Text = "Tick at least one AI in the Broadcast bar, then press Broadcast.";
                    return;
                }
                await SendTextToTabsAsync(text, targets, "Broadcast", "Prompt Library");
            }
            else
            {
                if (!_settings.ShowBroadcastBar) SetBroadcastBarVisible(true);
                PromptBox.Text = text;
                PromptBox.Focus();
                PromptBox.CaretIndex = PromptBox.Text.Length;
                StatusText.Text = "Prompt inserted. Edit it if needed, then press Broadcast.";
            }
        }

        // ---------- History ----------
        private async void OpenHistory()
        {
            var dlg = new HistoryWindow { Owner = this };
            if (dlg.ShowDialog() != true || dlg.ResendEntry == null) return;
            var entry = dlg.ResendEntry;
            var targets = _settings.Tabs.Where(t => t.Enabled && entry.ToIds.Contains(t.Id)).ToList();
            if (targets.Count == 0)
            {
                StatusText.Text = "Those AI tabs no longer exist or are hidden. The text is in the Broadcast box instead.";
                SetBroadcastBarVisible(true);
                PromptBox.Text = entry.Text;
                return;
            }
            await SendTextToTabsAsync(entry.Text, targets, entry.Mode, entry.From + " (re-sent)");
        }

        private void MenuLibrary_Click(object sender, RoutedEventArgs e) => OpenPromptLibrary();
        private void MenuHistory_Click(object sender, RoutedEventArgs e) => OpenHistory();
        private void LibraryButton_Click(object sender, RoutedEventArgs e) => OpenPromptLibrary();
    }
}
