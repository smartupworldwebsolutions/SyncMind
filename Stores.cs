using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OmniAIHub
{
    public class PromptTemplate
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
        public string Title { get; set; } = "New prompt";
        public string Category { get; set; } = "General";
        public string Text { get; set; } = "";
    }

    public class HistoryEntry
    {
        public DateTime Time { get; set; } = DateTime.Now;
        public string Mode { get; set; } = "Broadcast";
        public string From { get; set; } = "";
        public List<string> ToNames { get; set; } = new();
        public List<string> ToIds { get; set; } = new();
        public string Text { get; set; } = "";

        [JsonIgnore]
        public string Summary => $"{Time:yyyy-MM-dd HH:mm}  ·  {Mode}  ·  {From} → {string.Join(", ", ToNames)}";
        [JsonIgnore]
        public string Preview
        {
            get
            {
                string t = (Text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
                return t.Length > 160 ? t[..159] + "…" : t;
            }
        }
    }

    /// <summary>Small JSON files in %LOCALAPPDATA%\OmniAIHub (never in the install folder).</summary>
    public static class Stores
    {
        public const int MaxHistory = 500;
        private static string PromptsPath => Path.Combine(MainWindow.AppDataDir, "prompts.json");
        private static string HistoryPath => Path.Combine(MainWindow.AppDataDir, "sync_history.json");
        private static readonly JsonSerializerOptions Pretty = new() { WriteIndented = true };

        private static List<T>? Read<T>(string path)
        {
            try { return File.Exists(path) ? JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path)) : null; }
            catch { return null; }
        }

        private static void Write<T>(string path, List<T> items)
        {
            try
            {
                Directory.CreateDirectory(MainWindow.AppDataDir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(items, Pretty));
                File.Move(tmp, path, true);
            }
            catch { }
        }

        // Prompts are kept in memory after the first read; every save replaces the cache (write-through), so it never goes stale.
        private static List<PromptTemplate>? _promptCache;

        public static List<PromptTemplate> LoadPrompts()
        {
            if (_promptCache != null) return _promptCache.Select(p => new PromptTemplate { Id = p.Id, Title = p.Title, Category = p.Category, Text = p.Text }).ToList();
            var list = Read<PromptTemplate>(PromptsPath);
            if (list != null) { _promptCache = list; return LoadPrompts(); }
            list = new List<PromptTemplate>
            {
                new() { Title = "Review the last reply", Category = "Review", Text = "Please review this answer from another AI. Point out mistakes, missing points and what you would do better:\n\n{{last_reply}}" },
                new() { Title = "Summarise the last reply", Category = "Summaries", Text = "Summarise this in 5 short bullet points:\n\n{{last_reply}}" },
                new() { Title = "Explain simply", Category = "General", Text = "Explain this in plain, simple words for a non-technical person:\n\n" }
            };
            SavePrompts(list);
            return LoadPrompts();
        }

        public static void SavePrompts(List<PromptTemplate> items)
        {
            _promptCache = items.Select(p => new PromptTemplate { Id = p.Id, Title = p.Title, Category = p.Category, Text = p.Text }).ToList();
            Write(PromptsPath, items);
        }

        public static List<HistoryEntry> LoadHistory() => Read<HistoryEntry>(HistoryPath) ?? new List<HistoryEntry>();
        public static void SaveHistory(List<HistoryEntry> items) => Write(HistoryPath, items.Take(MaxHistory).ToList());

        public static void AddHistory(HistoryEntry entry)
        {
            var list = LoadHistory();
            list.Insert(0, entry);
            SaveHistory(list);
        }
    }
}
