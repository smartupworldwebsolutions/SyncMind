using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OmniAIHub
{
    public partial class PromptLibraryWindow : Window
    {
        private readonly List<PromptTemplate> _all;
        private PromptTemplate? _current;
        private bool _filling;

        /// <summary>Text the user picked (before {{last_reply}} is filled in). Null = nothing chosen.</summary>
        public string? ChosenText { get; private set; }
        public bool BroadcastNow { get; private set; }

        public PromptLibraryWindow()
        {
            InitializeComponent();
            _all = Stores.LoadPrompts();
            RefreshCategories();
            RefreshList();
            if (PromptList.Items.Count > 0) PromptList.SelectedIndex = 0;
            else New_Click(this, new RoutedEventArgs());
        }

        private void RefreshCategories()
        {
            _filling = true;
            string? keep = (CategoryFilter.SelectedItem as ComboBoxItem)?.Tag as string;
            CategoryFilter.Items.Clear();
            CategoryFilter.Items.Add(new ComboBoxItem { Content = "All categories", Tag = "" });
            foreach (var c in _all.Select(p => p.Category.Trim()).Where(c => c.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c))
                CategoryFilter.Items.Add(new ComboBoxItem { Content = c, Tag = c });
            CategoryFilter.SelectedItem = CategoryFilter.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as string) == keep) ?? CategoryFilter.Items[0];
            _filling = false;
        }

        private void RefreshList()
        {
            string q = SearchBox.Text.Trim();
            string cat = (CategoryFilter.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
            SearchHint.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            var items = _all.Where(p =>
                    (cat.Length == 0 || string.Equals(p.Category.Trim(), cat, StringComparison.OrdinalIgnoreCase)) &&
                    (q.Length == 0 || p.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || p.Text.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(p => p.Category).ThenBy(p => p.Title).ToList();
            _filling = true;
            PromptList.ItemsSource = items;
            if (_current != null && items.Contains(_current)) PromptList.SelectedItem = _current;
            _filling = false;
            InfoText.Text = $"{_all.Count} saved prompt{(_all.Count == 1 ? "" : "s")}";
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_filling || PromptList == null) return;
            RefreshList();
        }

        private void PromptList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_filling || PromptList.SelectedItem is not PromptTemplate p) return;
            Show(p);
        }

        private void Show(PromptTemplate p)
        {
            _current = p;
            TitleBox.Text = p.Title;
            CategoryBox.Text = p.Category;
            PromptTextBox.Text = p.Text;
        }

        private bool CaptureEditor()
        {
            if (string.IsNullOrWhiteSpace(PromptTextBox.Text))
            {
                InfoText.Text = "The prompt text is empty.";
                return false;
            }
            if (_current == null)
            {
                _current = new PromptTemplate();
                _all.Add(_current);
            }
            _current.Title = string.IsNullOrWhiteSpace(TitleBox.Text) ? "Untitled prompt" : TitleBox.Text.Trim();
            _current.Category = string.IsNullOrWhiteSpace(CategoryBox.Text) ? "General" : CategoryBox.Text.Trim();
            _current.Text = PromptTextBox.Text;
            Stores.SavePrompts(_all);
            return true;
        }

        private void New_Click(object sender, RoutedEventArgs e)
        {
            _current = null;
            _filling = true;
            PromptList.SelectedItem = null;
            _filling = false;
            TitleBox.Text = "";
            CategoryBox.Text = (CategoryFilter.SelectedItem as ComboBoxItem)?.Tag as string is { Length: > 0 } c ? c : "General";
            PromptTextBox.Text = "";
            TitleBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!CaptureEditor()) return;
            RefreshCategories();
            RefreshList();
            InfoText.Text = $"Saved \"{_current!.Title}\".";
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null || !_all.Contains(_current)) { New_Click(sender, e); return; }
            if (System.Windows.MessageBox.Show(this, $"Delete \"{_current.Title}\"?", "Prompt Library", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            _all.Remove(_current);
            Stores.SavePrompts(_all);
            _current = null;
            RefreshCategories();
            RefreshList();
            if (PromptList.Items.Count > 0) PromptList.SelectedIndex = 0; else New_Click(sender, e);
        }

        private void Placeholder_Click(object sender, RoutedEventArgs e)
        {
            int at = PromptTextBox.CaretIndex;
            PromptTextBox.Text = PromptTextBox.Text.Insert(at, "{{last_reply}}");
            PromptTextBox.CaretIndex = at + "{{last_reply}}".Length;
            PromptTextBox.Focus();
        }

        private void Finish(bool broadcast)
        {
            if (!CaptureEditor()) return;
            ChosenText = PromptTextBox.Text;
            BroadcastNow = broadcast;
            DialogResult = true;
        }

        private void Insert_Click(object sender, RoutedEventArgs e) => Finish(false);
        private void Broadcast_Click(object sender, RoutedEventArgs e) => Finish(true);
        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
