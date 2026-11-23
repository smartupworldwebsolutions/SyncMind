using System;
using System.Collections.Generic;

namespace OmniAIHub
{
    public class AiTabProfile
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = "Custom AI";
        public string ProviderType { get; set; } = "custom";
        public string Url { get; set; } = "https://";
        public string LastUrl { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public string InputSelector { get; set; } = "div[contenteditable='true'], textarea";
        public string SendButtonSelector { get; set; } = "button[aria-label*='Send'], button[data-testid*='send'], button[type='submit']";
        public string LastMessageSelector { get; set; } = "main";
    }

    public class AppUserSettings
    {
        public bool MinimizeToTray { get; set; } = false;
        public bool HideOnClose { get; set; } = true;
        public bool AutoSendOnSync { get; set; } = true;
        public bool AutoSwitchTabOnSync { get; set; } = true;
        public int MaxSyncChars { get; set; } = 14000;
        public List<AiTabProfile> Tabs { get; set; } = new();
    }

    public static class DefaultProviders
    {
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
