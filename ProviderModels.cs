using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace OmniAIHub
{
    public class AiTabProfile : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private string _accountName = "";
        private string _accountEmail = "";
        /// <summary>Short label for this login, e.g. "Work" or "Personal". Shown in tabs and dropdowns.</summary>
        public string AccountName { get => _accountName; set { _accountName = value ?? ""; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AccountName))); } }
        /// <summary>Optional email of this login (typed in by the user).</summary>
        public string AccountEmail { get => _accountEmail; set { _accountEmail = value ?? ""; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AccountEmail))); } }

        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        private string _name = "Custom AI";
        private string _url = "https://";
        public string Name { get => _name; set { _name = value ?? ""; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name))); } }
        public string ProviderType { get; set; } = "custom";
        public string Url { get => _url; set { _url = value ?? ""; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Url))); } }
        /// <summary>Optional colour for the tab dot, e.g. #22C55E. Empty = the AI's normal colour.</summary>
        public string AccentColor { get; set; } = "";

        public AiTabProfile Clone() => (AiTabProfile)MemberwiseCloneWithoutEvents();
        private object MemberwiseCloneWithoutEvents()
        {
            var c = (AiTabProfile)MemberwiseClone();
            c.PropertyChanged = null;
            return c;
        }
        public string LastUrl { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public string InputSelector { get; set; } = "div[contenteditable='true'], textarea";
        public string SendButtonSelector { get; set; } = "button[aria-label*='Send'], button[data-testid*='send'], button[type='submit']";
        public string LastMessageSelector { get; set; } = "main";
        /// <summary>Page zoom for this tab, 80-150 (100 = normal).</summary>
        public int ZoomPercent { get; set; } = 100;
        /// <summary>Optional custom CSS injected into this tab's pages after they load.</summary>
        public string CustomCss { get; set; } = "";
    }

    public class AppUserSettings
    {
        public bool MinimizeToTray { get; set; } = false;
        public bool HideOnClose { get; set; } = true;
        public bool AutoSendOnSync { get; set; } = true;
        public bool AutoSwitchTabOnSync { get; set; } = true;
        public int MaxSyncChars { get; set; } = 14000;
        /// <summary>"name" or "email": which account label is shown in tab headers and dropdowns.</summary>
        public string AccountLabelMode { get; set; } = "name";
        /// <summary>Tab ids ticked as broadcast targets. null = default (first three enabled tabs).</summary>
        public List<string>? BroadcastTabIds { get; set; }
        /// <summary>Show the slim Broadcast bar at the bottom (Ctrl+B toggles).</summary>
        public bool ShowBroadcastBar { get; set; } = false;
        /// <summary>Bumped when a one-time settings migration has run (2 = Broadcast bar hidden by default).</summary>
        public int SettingsVersion { get; set; } = 0;
        /// <summary>"default" or "compact" (icon-only tabs, smaller bars). Set in Settings > Design.</summary>
        /// <summary>Colour theme id (midnight, graphite, ocean ...).</summary>
        public string ThemeName { get; set; } = "midnight";
        /// <summary>Accent colour id, or "auto" = the theme's own accent.</summary>
        public string AccentName { get; set; } = "auto";
        /// <summary>Text / interface size: 90, 100, 115 or 130.</summary>
        public int UiScalePercent { get; set; } = 100;
        public string LayoutMode { get; set; } = "default";
        /// <summary>Skip the "hide this tab?" question for tabs that were never loaded (nothing to lose).</summary>
        public bool SkipCloseConfirmForUnloaded { get; set; } = false;
        /// <summary>After the visible tab opens, open the other tabs one by one in the background.</summary>
        public bool PreloadTabsInBackground { get; set; } = true;
        /// <summary>Recently hidden tab ids, newest last (max 10). Ctrl+Shift+T brings the newest back.</summary>
        public List<string> ClosedTabIds { get; set; } = new();
        /// <summary>Sync wrapper: "raw", "factcheck", "improve", "summarize" or "lib:&lt;prompt id&gt;".</summary>
        public string SyncWrapper { get; set; } = "raw";
        public bool GlobalHotkeyEnabled { get; set; } = true;
        /// <summary>For example "Alt+Shift+Space". Modifiers: Ctrl, Alt, Shift, Win.</summary>
        public string GlobalHotkey { get; set; } = "Alt+Shift+Space";
        public List<AiTabProfile> Tabs { get; set; } = new();

        public string LabelFor(AiTabProfile t)
        {
            string first = AccountLabelMode == "email" ? t.AccountEmail : t.AccountName;
            string second = AccountLabelMode == "email" ? t.AccountName : t.AccountEmail;
            string label = !string.IsNullOrWhiteSpace(first) ? first.Trim() : (second ?? "").Trim();
            return label;
        }

        /// <summary>"Claude (Work)" - or just "Claude" when there is no label.</summary>
        public string DisplayName(AiTabProfile t)
        {
            string label = LabelFor(t);
            if (label.Length == 0 || t.Name.Contains(label, System.StringComparison.OrdinalIgnoreCase)) return t.Name;
            if (label.Length > 26) label = label[..25] + "…";
            return $"{t.Name} ({label})";
        }
    }

    public static class DefaultProviders
    {
        /// <summary>Guess the AI from its web address.</summary>
        public static string DetectType(string url)
        {
            string lower = (url ?? "").ToLowerInvariant();
            if (lower.Contains("gemini.google")) return "gemini";
            if (lower.Contains("chatgpt.com") || lower.Contains("chat.openai")) return "chatgpt";
            if (lower.Contains("claude.ai")) return "claude";
            if (lower.Contains("deepseek")) return "deepseek";
            if (lower.Contains("mistral")) return "mistral";
            if (lower.Contains("perplexity")) return "perplexity";
            if (lower.Contains("grok")) return "grok";
            if (lower.Contains("kimi")) return "kimi";
            if (lower.Contains("copilot.microsoft")) return "copilot";
            if (lower.Contains("deepai")) return "deepai";
            return "custom";
        }

        /// <summary>The built-in selectors for an AI type (a blank custom profile for unknown types).</summary>
        public static AiTabProfile DefaultFor(string providerType) =>
            GetDefaults().FirstOrDefault(p => p.ProviderType == providerType) ?? new AiTabProfile { ProviderType = "custom" };

        /// <summary>True when the user changed the reply selector away from the built-in one (or it is a custom AI).</summary>
        public static bool ReplySelectorIsCustom(AiTabProfile t)
        {
            if (string.IsNullOrWhiteSpace(t.LastMessageSelector)) return false;
            if (t.ProviderType == "custom") return t.LastMessageSelector.Trim() != "main";
            return t.LastMessageSelector.Trim() != DefaultFor(t.ProviderType).LastMessageSelector.Trim();
        }

        public static string DotColorFor(AiTabProfile t)
        {
            string c = (t.AccentColor ?? "").Trim();
            if (System.Text.RegularExpressions.Regex.IsMatch(c, "^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")) return c;
            return AccentFor(t.ProviderType);
        }

        /// <summary>Colour of the small dot shown on each AI tab.</summary>
        public static string AccentFor(string providerType) => providerType switch
        {
            "gemini" => "#4285F4",
            "chatgpt" => "#10A37F",
            "claude" => "#D97757",
            "deepseek" => "#4D6BFE",
            "mistral" => "#FA520F",
            "perplexity" => "#20B8CD",
            "grok" => "#E5E7EB",
            "kimi" => "#8B5CF6",
            "copilot" => "#0EA5E9",
            "deepai" => "#F59E0B",
            _ => "#9CA3AF"
        };

        public static List<AiTabProfile> GetDefaults() => new()
        {
            new AiTabProfile
            {
                Id = "gemini",
                Name = "Gemini",
                ProviderType = "gemini",
                Url = "https://gemini.google.com/app",
                InputSelector = "div.ql-editor[contenteditable='true'], div[contenteditable='true']",
                SendButtonSelector = "button[aria-label*='Send'], button.send-button",
                LastMessageSelector = "model-response, .model-response"
            },
            new AiTabProfile
            {
                Id = "chatgpt",
                Name = "ChatGPT",
                ProviderType = "chatgpt",
                Url = "https://chatgpt.com",
                InputSelector = "#prompt-textarea, div[contenteditable='true'], textarea",
                SendButtonSelector = "button[data-testid='send-button'], button[aria-label*='Send']",
                LastMessageSelector = "[data-message-author-role='assistant'], article"
            },
            new AiTabProfile
            {
                Id = "claude",
                Name = "Claude",
                ProviderType = "claude",
                Url = "https://claude.ai",
                InputSelector = "div.ProseMirror[contenteditable='true'], div[contenteditable='true']",
                SendButtonSelector = "button[aria-label*='Send'], button[type='submit']",
                LastMessageSelector = ".font-claude-response, [data-testid='assistant-message']"
            },
            new AiTabProfile
            {
                Id = "deepseek",
                Name = "DeepSeek",
                ProviderType = "deepseek",
                Url = "https://chat.deepseek.com",
                InputSelector = "textarea, div[contenteditable='true']",
                SendButtonSelector = "div[role='button'][aria-disabled='false'], button[type='submit']"
            },
            new AiTabProfile
            {
                Id = "mistral",
                Name = "Mistral Vibe",
                ProviderType = "mistral",
                Url = "https://chat.mistral.ai",
                InputSelector = "textarea, div[contenteditable='true']",
                SendButtonSelector = "button[type='submit'], button[aria-label*='Send']"
            },
            new AiTabProfile
            {
                Id = "perplexity",
                Name = "Perplexity",
                ProviderType = "perplexity",
                Url = "https://www.perplexity.ai",
                InputSelector = "textarea, div[contenteditable='true']",
                SendButtonSelector = "button[aria-label*='Submit'], button[aria-label*='Send']"
            },
            new AiTabProfile
            {
                Id = "grok",
                Name = "Grok",
                ProviderType = "grok",
                Url = "https://grok.com/chat",
                InputSelector = "textarea, div[contenteditable='true']",
                SendButtonSelector = "button[type='submit'], button[aria-label*='Send']"
            },
            new AiTabProfile
            {
                Id = "kimi",
                Name = "Kimi",
                ProviderType = "kimi",
                Url = "https://www.kimi.com",
                InputSelector = "div[contenteditable='true'], textarea",
                SendButtonSelector = "button[type='submit'], button[aria-label*='Send']"
            },
            new AiTabProfile
            {
                Id = "copilot",
                Name = "Copilot",
                ProviderType = "copilot",
                Url = "https://copilot.microsoft.com",
                InputSelector = "textarea, div[contenteditable='true']",
                SendButtonSelector = "button[aria-label*='Submit'], button[aria-label*='Send']"
            },
            new AiTabProfile
            {
                Id = "deepai",
                Name = "DeepAI",
                ProviderType = "deepai",
                Url = "https://deepai.org/chat",
                InputSelector = "textarea, div[contenteditable='true']",
                SendButtonSelector = "button[type='submit'], button#chatSubmitButton"
            }
        };
    }
}
