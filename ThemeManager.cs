using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace OmniAIHub
{
    /// <summary>Colour themes, accent colours and text size. Every colour in the XAML is a DynamicResource key (…Brush), so swapping them here re-colours the whole app live.</summary>
    internal static class ThemeManager
    {
        public record ThemeInfo(string Id, string Label, double Hue, double Sat, string DefaultAccent);
        public record AccentInfo(string Id, string Label, double Hue, double Sat);

        public static readonly ThemeInfo[] Themes =
        {
            new("midnight", "Midnight (default)", 228, 0.20, "indigo"),
            new("graphite", "Graphite", 220, 0.03, "blue"),
            new("slate",    "Slate",    215, 0.14, "blue"),
            new("ocean",    "Ocean",    205, 0.38, "teal"),
            new("forest",   "Forest",   150, 0.22, "green"),
            new("plum",     "Plum",     285, 0.26, "purple"),
            new("ember",    "Ember",     15, 0.22, "orange"),
            new("black",    "Pure black", 230, 0.06, "indigo"),
        };

        public static readonly AccentInfo[] Accents =
        {
            new("indigo", "Indigo", 243, 0.75), new("blue", "Blue", 217, 0.90), new("teal", "Teal", 175, 0.80),
            new("green", "Green", 142, 0.70), new("amber", "Amber", 42, 0.92), new("orange", "Orange", 24, 0.92),
            new("red", "Red", 2, 0.80), new("pink", "Pink", 330, 0.80), new("purple", "Purple", 270, 0.75),
        };

        public static readonly string[] DotColours =
            { "#22C55E", "#3B82F6", "#8B5CF6", "#EC4899", "#EF4444", "#F59E0B", "#14B8A6", "#E5E7EB" };

        public static readonly double[] Scales = { 0.9, 1.0, 1.15, 1.3 };
        public static readonly string[] ScaleLabels = { "Small", "Normal", "Large", "Extra large" };

        public static double UiScale { get; private set; } = 1.0;
        public static event Action? Changed;

        /// <summary>Reads just the look settings from settings.json so the first window already has the right colours.</summary>
        public static void ApplySaved()
        {
            string theme = "midnight", accent = "auto"; int scale = 100;
            try
            {
                string path = Path.Combine(MainWindow.AppDataDir, "settings.json");
                if (File.Exists(path))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(path));
                    var r = doc.RootElement;
                    if (r.TryGetProperty("ThemeName", out var t) && t.ValueKind == JsonValueKind.String) theme = t.GetString() ?? theme;
                    if (r.TryGetProperty("AccentName", out var a) && a.ValueKind == JsonValueKind.String) accent = a.GetString() ?? accent;
                    if (r.TryGetProperty("UiScalePercent", out var s) && s.ValueKind == JsonValueKind.Number) scale = s.GetInt32();
                }
            }
            catch { }
            Apply(theme, accent, scale);
        }

        public static void Apply(string themeId, string accentId, int scalePercent)
        {
            var th = Themes.FirstOrDefault(t => t.Id == themeId) ?? Themes[0];
            string accId = accentId == "auto" || string.IsNullOrEmpty(accentId) ? th.DefaultAccent : accentId;
            var ac = Accents.FirstOrDefault(a => a.Id == accId) ?? Accents[0];
            bool original = th.Id == "midnight" && ac.Id == "indigo";
            var res = Application.Current.Resources;

            void Set(string key, string hex) => res[key + "Brush"] = Frozen(hex);

            if (original)
            {
                foreach (var kv in Midnight) Set(kv.Key, kv.Value);
            }
            else
            {
                double h = th.Hue, s = th.Sat;
                bool black = th.Id == "black";
                double d = black ? -0.05 : 0;
                Set("Bg", black ? "#000000" : Hsl(h, s, 0.07));
                Set("PanelDeep", Hsl(h, s, Math.Max(0.02, 0.085 + d)));
                Set("Panel", Hsl(h, s, Math.Max(0.03, 0.105 + d)));
                Set("Panel2", Hsl(h, s, 0.13 + d));
                Set("Hover2", Hsl(h, s, 0.15 + d));
                Set("Line", Hsl(h, s, 0.17 + d / 2));
                Set("Line2", Hsl(h, s, 0.20 + d / 2));
                Set("Line3", Hsl(h, s, 0.25 + d / 2));
                Set("Hover", Hsl(h, s, 0.17 + d / 2));
                Set("Hover3", Hsl(h, s, 0.155 + d / 2));
                Set("Press", Hsl(h, s, 0.09 + d));
                Set("HoverLine", Hsl(h, Math.Min(0.5, s + 0.15), 0.36));
                if (ac.Id == "indigo")
                    foreach (var k in new[] { "Accent", "AccentHover", "AccentPress", "AccentLine", "AccentText", "AccentSoft", "AccentChip" }) Set(k, Midnight[k]);
            }
            if (!(original || ac.Id == "indigo"))
            {
                Set("Accent", Hsl(ac.Hue, ac.Sat, 0.42));
                Set("AccentHover", Hsl(ac.Hue, ac.Sat, 0.50));
                Set("AccentPress", Hsl(ac.Hue, ac.Sat, 0.33));
                Set("AccentLine", Hsl(ac.Hue, Math.Min(1, ac.Sat + 0.1), 0.66));
                Set("AccentText", Hsl(ac.Hue, Math.Min(1, ac.Sat + 0.15), 0.79));
                Set("AccentSoft", Hsl(ac.Hue, Math.Min(1, ac.Sat + 0.2), 0.88));
                Set("AccentChip", Hsl(ac.Hue, ac.Sat * 0.5, 0.27));
            }
            if (ac.Id != "indigo" && original) { }

            UiScale = Scales.OrderBy(x => Math.Abs(x - scalePercent / 100.0)).First();
            Changed?.Invoke();
        }

        /// <summary>Scales a dialog (text, buttons, spacing) to the chosen text size.</summary>
        public static void ScaleWindow(Window w)
        {
            if (w.Content is not FrameworkElement root || ReferenceEquals(w, Application.Current.MainWindow)) return;
            double s = Math.Min(UiScale, 1.15);
            if (Math.Abs(s - 1.0) < 0.001) return;
            root.LayoutTransform = new ScaleTransform(s, s);
            if (w.Width > 0 && !double.IsNaN(w.Width)) w.Width *= s;
            if (w.Height > 0 && !double.IsNaN(w.Height)) w.Height *= s;
            if (w.MinWidth > 0) w.MinWidth *= s;
            if (w.MinHeight > 0) w.MinHeight *= s;
            var area = SystemParameters.WorkArea;
            if (w.Width > area.Width) w.Width = area.Width - 20;
            if (w.Height > area.Height) w.Height = area.Height - 20;
        }

        private static readonly Dictionary<string, string> Midnight = new()
        {
            ["Bg"] = "#0F1117", ["PanelDeep"] = "#141829", ["Panel"] = "#161925", ["Panel2"] = "#1C2033", ["Hover2"] = "#1E243B",
            ["Line"] = "#262B3D", ["Line2"] = "#2E3448", ["Line3"] = "#3A4160", ["Hover"] = "#262C47", ["Hover3"] = "#222842",
            ["Press"] = "#141726", ["HoverLine"] = "#4F5B93", ["Accent"] = "#4338CA", ["AccentHover"] = "#4F46E5", ["AccentPress"] = "#3730A3",
            ["AccentLine"] = "#818CF8", ["AccentText"] = "#A5B4FC", ["AccentSoft"] = "#C7D2FE", ["AccentChip"] = "#2E3560",
        };

        public static IEnumerable<string> PaletteKeys => Midnight.Keys;
        public static string Hex(string key) => Midnight[key];

        private static SolidColorBrush Frozen(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        /// <summary>Preview colour of a theme (its window background) for the picker.</summary>
        public static string PreviewBg(ThemeInfo t) => t.Id == "midnight" ? Midnight["Bg"] : t.Id == "black" ? "#000000" : Hsl(t.Hue, t.Sat, 0.07);
        public static string PreviewPanel(ThemeInfo t) => t.Id == "midnight" ? Midnight["Panel"] : Hsl(t.Hue, t.Sat, t.Id == "black" ? 0.06 : 0.105);
        public static string AccentPreview(AccentInfo a) => a.Id == "indigo" ? Midnight["AccentLine"] : Hsl(a.Hue, a.Sat, 0.55);

        private static string Hsl(double h, double s, double l)
        {
            l = Math.Clamp(l, 0, 1); s = Math.Clamp(s, 0, 1);
            double c = (1 - Math.Abs(2 * l - 1)) * s, hp = (h % 360) / 60.0, x = c * (1 - Math.Abs(hp % 2 - 1)), m = l - c / 2;
            (double r, double g, double b) = hp switch
            {
                < 1 => (c, x, 0.0), < 2 => (x, c, 0.0), < 3 => (0.0, c, x), < 4 => (0.0, x, c), < 5 => (x, 0.0, c), _ => (c, 0.0, x)
            };
            byte B(double v) => (byte)Math.Round(Math.Clamp(v + m, 0, 1) * 255);
            return $"#{B(r):X2}{B(g):X2}{B(b):X2}";
        }
    }
}
