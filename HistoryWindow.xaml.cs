using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OmniAIHub
{
    public partial class HistoryWindow : Window
    {
        private List<HistoryEntry> _all;

        /// <summary>The entry the user wants sent again. Null = nothing.</summary>
        public HistoryEntry? ResendEntry { get; private set; }

        public HistoryWindow()
        {
            InitializeComponent();
            _all = Stores.LoadHistory();
            ModeFilter.SelectedIndex = 0;
            Refresh();
        }

        private void Refresh()
        {
            if (EntryList == null || ModeFilter == null) return;
            string q = SearchBox.Text.Trim();
            string mode = (ModeFilter.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
            SearchHint.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            var items = _all.Where(h =>
                    (mode.Length == 0 || h.Mode == mode) &&
                    (q.Length == 0 || h.Text.Contains(q, StringComparison.OrdinalIgnoreCase) || h.Summary.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            EntryList.ItemsSource = items;
            if (items.Count > 0) EntryList.SelectedIndex = 0; else DetailBox.Text = "";
            InfoText.Text = $"Showing {items.Count} of {_all.Count} (the last {Stores.MaxHistory} are kept)";
        }

        private void Filter_Changed(object sender, EventArgs e) => Refresh();

        private void EntryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DetailBox.Text = (EntryList.SelectedItem as HistoryEntry)?.Text ?? "";
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            if (EntryList.SelectedItem is not HistoryEntry h) return;
            try { System.Windows.Clipboard.SetText(h.Text); InfoText.Text = "Copied to the clipboard."; }
            catch { InfoText.Text = "Could not use the clipboard, try again."; }
        }

        private void Resend_Click(object sender, RoutedEventArgs e)
        {
            if (EntryList.SelectedItem is not HistoryEntry h) return;
            ResendEntry = h;
            DialogResult = true;
        }

        private void ClearAll_Click(object sender, RoutedEventArgs e)
        {
            if (_all.Count == 0) return;
            if (System.Windows.MessageBox.Show(this, "Delete the whole Sync & Broadcast history?", "History", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            _all = new List<HistoryEntry>();
            Stores.SaveHistory(_all);
            Refresh();
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
