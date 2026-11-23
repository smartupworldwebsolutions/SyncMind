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
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OmniAIHub
{
    /// <summary>Quick "Add an AI" picker: tick AIs from a big list (or type any address) and they become new tabs.</summary>
    public partial class AddAiWindow : Window
    {
        private readonly List<AiTabProfile> _existing;
        private readonly HashSet<CatalogAi> _picked = new();
        public List<AiTabProfile> Result { get; } = new();

        public AddAiWindow(IEnumerable<AiTabProfile> existing)
        {
            InitializeComponent();
            _existing = existing.ToList();
            Build();
            Loaded += (_, _) => SearchBox.Focus();
        }

        private static string Host(string url)
        {
            try { return new Uri(url).Host.ToLowerInvariant().Replace("www.", ""); } catch { return url.ToLowerInvariant(); }
        }

        private bool AlreadyAdded(CatalogAi ai) => _existing.Any(t => Host(t.Url) == Host(ai.Url));

        private void Build()
        {
            string q = SearchBox.Text.Trim();
            ListHost.Children.Clear();
            foreach (string cat in AiCatalog.Categories)
            {
                var items = AiCatalog.All.Where(a => a.Category == cat &&
                    (q.Length == 0 || a.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || a.Category.Contains(q, StringComparison.OrdinalIgnoreCase) || a.Url.Contains(q, StringComparison.OrdinalIgnoreCase))).ToList();
                if (items.Count == 0) continue;
                ListHost.Children.Add(new TextBlock { Text = cat, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("AccentTextBrush"), Margin = new Thickness(0, 10, 0, 6) });
                if (cat == AiCatalog.Chat)
                    ListHost.Children.Add(new TextBlock { Text = "Sync, Broadcast and Synthesize work with these.", FontSize = 11, Foreground = Brushes.Gray, Margin = new Thickness(0, -3, 0, 6) });
                var wrap = new WrapPanel();
                foreach (var ai in items) wrap.Children.Add(Card(ai));
                ListHost.Children.Add(wrap);
            }
            if (ListHost.Children.Count == 0)
                ListHost.Children.Add(new TextBlock { Text = "No match. Use the box below to add any website by its address.", Foreground = Brushes.Gray, Margin = new Thickness(0, 20, 0, 0) });
            UpdateButton();
        }

        private FrameworkElement Card(CatalogAi ai)
        {
            bool picked = _picked.Contains(ai);
            bool added = AlreadyAdded(ai);
            var dot = new Border
            {
                Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 9, 0),
                Background = new SolidColorBrush(Palette(ai.Name)),
                Child = new TextBlock { Text = ai.Name.Substring(0, 1).ToUpperInvariant(), Foreground = Brushes.White, FontWeight = FontWeights.Bold, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock { Text = ai.Name, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 150 });
            text.Children.Add(new TextBlock { Text = picked ? (added ? "✓ selected (as another account)" : "✓ selected") : added ? "already added - click for 2nd account" : Host(ai.Url), FontSize = 10.5, Foreground = picked ? (Brush)FindResource("AccentTextBrush") : Brushes.Gray, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 150 });
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(dot); row.Children.Add(text);
            var card = new Border
            {
                Width = 205, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 8, 10, 8), CornerRadius = new CornerRadius(8), Cursor = Cursors.Hand,
                Background = (Brush)FindResource(picked ? "AccentChipBrush" : "PanelBrush"),
                BorderBrush = (Brush)FindResource(picked ? "AccentLineBrush" : "LineBrush"), BorderThickness = new Thickness(1),
                ToolTip = ai.Name + " - " + ai.Url, Child = row
            };
            card.MouseLeftButtonUp += (_, _) => { if (!_picked.Remove(ai)) _picked.Add(ai); Build(); };
            return card;
        }

        private static System.Windows.Media.Color Palette(string name)
        {
            System.Windows.Media.Color[] c = { System.Windows.Media.Color.FromRgb(0x4F, 0x46, 0xE5), System.Windows.Media.Color.FromRgb(0x0E, 0x8F, 0xA8), System.Windows.Media.Color.FromRgb(0x16, 0xA3, 0x4A), System.Windows.Media.Color.FromRgb(0xD9, 0x77, 0x06),
                          System.Windows.Media.Color.FromRgb(0xDB, 0x27, 0x77), System.Windows.Media.Color.FromRgb(0x7C, 0x3A, 0xED), System.Windows.Media.Color.FromRgb(0xDC, 0x26, 0x26), System.Windows.Media.Color.FromRgb(0x25, 0x63, 0xEB) };
            int h = 0; foreach (char ch in name) h = h * 31 + ch;
            return c[Math.Abs(h) % c.Length];
        }

        private void UpdateButton()
        {
            AddButton.Content = _picked.Count == 0 ? "Add" : $"Add {_picked.Count} AI{(_picked.Count == 1 ? "" : "s")}";
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (IsLoaded) Build(); }

        private AiTabProfile MakeTab(string name, string url, string account)
        {
            string type = DefaultProviders.DetectType(url);
            var d = DefaultProviders.DefaultFor(type);
            return new AiTabProfile
            {
                Id = $"{type}-{Guid.NewGuid().ToString("N")[..6]}", Name = name, ProviderType = type, Url = url, Enabled = true,
                AccountName = account, InputSelector = d.InputSelector, SendButtonSelector = d.SendButtonSelector, LastMessageSelector = d.LastMessageSelector
            };
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            foreach (var ai in AiCatalog.All.Where(_picked.Contains))
            {
                int n = _existing.Count(t => Host(t.Url) == Host(ai.Url));
                var tab = MakeTab(ai.Name, ai.Url, n > 0 ? $"Account {n + 1}" : "");
                Result.Add(tab); _existing.Add(tab);
            }
            string url = CustomUrlBox.Text.Trim();
            if (url.Length > 8)
            {
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) url = "https://" + url;
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http") || !uri.Host.Contains('.'))
                { InfoText.Text = "That web address does not look right."; return; }
                string nm = CustomNameBox.Text.Trim();
                Result.Add(MakeTab(nm.Length > 0 ? nm : uri.Host, url, ""));
            }
            if (Result.Count == 0) { InfoText.Text = "Click one or more AIs above (or type a web address) first."; return; }
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    }
}
