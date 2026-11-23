using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OmniAIHub
{
    /// <summary>Lets the user pick which AI tabs to compare and which tab judges. The main window does the sending.</summary>
    public partial class SynthesizeWindow : Window
    {
        public const string DefaultInstruction =
            "Compare these AI responses, point out any contradictions or missing details, and synthesize the single best answer:";

        public List<string> SourceIds { get; } = new();
        public string? JudgeId { get; private set; }
        public string Instruction { get; private set; } = DefaultInstruction;
        public bool AutoSend { get; private set; } = true;

        private readonly List<System.Windows.Controls.CheckBox> _boxes = new();

        public SynthesizeWindow(AppUserSettings settings, string? activeId, bool autoSend)
        {
            InitializeComponent();
            var tabs = settings.Tabs.Where(t => t.Enabled).ToList();
            foreach (var t in tabs)
            {
                var cb = new System.Windows.Controls.CheckBox
                {
                    Content = settings.DisplayName(t), Tag = t.Id, Foreground = System.Windows.Media.Brushes.White,
                    Margin = new Thickness(0, 3, 0, 3), IsChecked = t.Id != activeId
                };
                _boxes.Add(cb);
                SourcePanel.Children.Add(cb);
                JudgeCombo.Items.Add(new ComboBoxItem { Content = settings.DisplayName(t), Tag = t.Id });
            }
            int judge = tabs.FindIndex(t => t.Id == activeId);
            JudgeCombo.SelectedIndex = judge >= 0 ? judge : (tabs.Count > 0 ? 0 : -1);
            JudgeCombo.SelectionChanged += (_, _) => InfoText.Text = "";
            InstructionBox.Text = DefaultInstruction;
            AutoSendBox.IsChecked = autoSend;
        }

        private void Go_Click(object sender, RoutedEventArgs e)
        {
            JudgeId = (JudgeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            SourceIds.Clear();
            SourceIds.AddRange(_boxes.Where(b => b.IsChecked == true).Select(b => b.Tag.ToString()!).Where(id => id != JudgeId));
            if (JudgeId == null) { InfoText.Text = "Pick a Judge AI."; return; }
            if (SourceIds.Count < 2) { InfoText.Text = "Tick at least two AIs (not the Judge)."; return; }
            Instruction = string.IsNullOrWhiteSpace(InstructionBox.Text) ? DefaultInstruction : InstructionBox.Text.Trim();
            AutoSend = AutoSendBox.IsChecked == true;
            DialogResult = true;
        }
    }
}
